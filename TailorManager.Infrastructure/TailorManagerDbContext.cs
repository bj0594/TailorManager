using Microsoft.EntityFrameworkCore;
using TailorManager.Core;

namespace TailorManager.Infrastructure;

// The database (§3, Data). The lists on an order become tables of their own by convention.
// A change here needs a migration: dotnet ef migrations add <Name> --project TailorManager.Infrastructure --startup-project TailorManager.Api
public class TailorManagerDbContext : DbContext
{
    public TailorManagerDbContext(DbContextOptions<TailorManagerDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();

        // The order numbers come from a sequence that starts at 1001 (§6). The column's default takes the next one,
        // and EF reads it back after SaveChanges.
        modelBuilder.HasSequence<int>("OrderNumbers").StartsAt(1001);
        modelBuilder.Entity<Order>().Property(o => o.OrderNumber).HasDefaultValueSql("nextval('\"OrderNumbers\"')");
        modelBuilder.Entity<Order>().HasIndex(o => o.OrderNumber).IsUnique();

        // The lines on an order get their id in Core (Guid.NewGuid()), not from the database.
        // Without ValueGeneratedNever, EF thinks a new line with an id is an old one, and the save fails.
        modelBuilder.Entity<OrderHistoryEntry>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<Payment>().Property(p => p.Id).ValueGeneratedNever();
        modelBuilder.Entity<CustomerDecisionRequest>().Property(r => r.Id).ValueGeneratedNever();
        modelBuilder.Entity<CustomerApproval>().Property(a => a.Id).ValueGeneratedNever();
        modelBuilder.Entity<PriceAdjustment>().Property(a => a.Id).ValueGeneratedNever();
        modelBuilder.Entity<FittingAppointment>().Property(f => f.Id).ValueGeneratedNever();
        modelBuilder.Entity<CommunicationEntry>().Property(c => c.Id).ValueGeneratedNever();
        modelBuilder.Entity<OrderLine>().Property(l => l.Id).ValueGeneratedNever();
        modelBuilder.Entity<Notification>().Property(n => n.Id).ValueGeneratedNever();
        modelBuilder.Entity<Notification>().HasIndex(n => n.EmployeeId);

        // Milestone 3: the measurements and the signatures are deleted with the order, and when they are taken out of the list
        // (the anonymization in OrderService.Privacy.cs), so none is left without its order.
        modelBuilder.Entity<Order>().HasMany(o => o.Measurements).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Measurement>().Property(m => m.Id).ValueGeneratedNever();
        modelBuilder.Entity<Order>().HasMany(o => o.Signatures).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<OrderSignature>().Property(s => s.Id).ValueGeneratedNever();

        // Milestone 4: the timers for work by the hour.
        modelBuilder.Entity<WorkTimer>().Property(t => t.Id).ValueGeneratedNever();

        // A transaction reference is registered once (§6), also when two requests come at the same time (milestone 3).
        modelBuilder.Entity<Payment>().HasIndex(p => p.TransactionReference).IsUnique();

        // The invoices are kept like the payments (the bookkeeping rules), also when the customer is anonymized.
        modelBuilder.Entity<Invoice>().Property(i => i.Id).ValueGeneratedNever();

        // The delivery status and the replies look up the provider's message id (milestone 2).
        modelBuilder.Entity<CommunicationEntry>().HasIndex(c => c.ProviderMessageId);

        // The fixed product list (§6): the same products and ids as FakeProductRepository. OrderTypes is an integer array.
        modelBuilder.Entity<Product>().Property(p => p.Id).ValueGeneratedNever();
        modelBuilder.Entity<Product>().HasData(ProductCatalog.All);
    }
}
