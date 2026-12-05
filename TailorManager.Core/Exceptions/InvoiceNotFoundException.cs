namespace TailorManager.Core;

// No invoice with the id on the order (milestone 3). It is a KeyNotFoundException, so the API answers 404.
public class InvoiceNotFoundException(Guid id) : KeyNotFoundException($"Invoice {id} was not found.");
