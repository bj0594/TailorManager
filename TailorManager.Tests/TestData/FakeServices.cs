using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The services with fake repositories that share their data, and the example values from §4.
// One line in Arrange makes what a test needs: var order = _app.AddOrder(); makes the customer and the order,
// with Employee as the logged-in employee.
public class FakeServices
{
    public FakeCustomerRepository CustomerRepository { get; } = new();
    public FakeOrderRepository OrderRepository { get; } = new();
    public FakeProductRepository ProductRepository { get; } = new();
    public FakeNotificationRepository NotificationRepository { get; } = new();
    public FakeUserRepository UserRepository { get; } = new();
    public FakeSmsSender SmsSender { get; } = new();
    public FakeEmailSender EmailSender { get; } = new();

    public CustomerService Customers { get; }
    public OrderService Orders { get; }
    public MessageService Messages { get; }

    // The logged-in employee the order methods get, shown as "Kari N." in the history.
    public User Employee { get; } = TestData.NewEmployee();

    // The clock the services read the time from. A test moves it with Clock.Advance(...).
    public TestClock Clock { get; } = new();

    public FakeServices()
    {
        Customers = new CustomerService(CustomerRepository);
        Orders = new OrderService(OrderRepository, CustomerRepository, ProductRepository, NotificationRepository, Clock);
        Messages = new MessageService(OrderRepository, CustomerRepository, UserRepository, NotificationRepository, SmsSender, EmailSender, Clock);
        UserRepository.Add(Employee);
    }

    public Customer AddCustomer(string name = Examples.CustomerName) =>
        Customers.AddCustomer(name, Examples.CustomerPhone, Examples.CustomerEmail, Examples.CustomerAddress);

    // Makes a new customer for the order, unless the test gives the id of one.
    public Order AddOrder(Guid? customerId = null, string workDescription = Examples.WorkDescription, decimal agreedPrice = Examples.AgreedPrice) =>
        Orders.AddOrder(customerId ?? AddCustomer().Id, OrderType.NewGarment, workDescription, TestData.ManualLine(agreedPrice), null, null, Employee);

    // An order that is InProgress: made and started by Employee.
    public Order AddOrderInProgress(decimal agreedPrice = Examples.AgreedPrice)
    {
        var order = AddOrder(agreedPrice: agreedPrice);
        return Orders.StartOrder(order.Id, Employee);
    }

    // The customer's written answer: an incoming email on the order (TestData.NewCommunication), and its id.
    public Guid AddCustomerResponse(Guid orderId)
    {
        var response = TestData.NewCommunication();
        Orders.RecordCommunication(orderId, response, Employee);
        return response.Id;
    }

    // An order that is Delivered: made, started, marked and paid in full, by Employee. The transaction is new every time.
    public Order AddDeliveredOrder(Guid? customerId = null)
    {
        var order = AddOrder(customerId);
        Orders.StartOrder(order.Id, Employee);
        Orders.MarkReadyForPickup(order.Id, Employee);
        return Orders.RegisterPayment(order.Id, order.OutstandingBalance, $"TX-{Guid.NewGuid()}", Employee);
    }

    // An order that is ReadyForPickup: made, started and marked by Employee.
    public Order AddOrderReadyForPickup(decimal agreedPrice = Examples.AgreedPrice) =>
        Orders.MarkReadyForPickup(AddOrderInProgress(agreedPrice).Id, Employee);
}
