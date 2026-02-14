using System;
using System.Collections.Generic;
using System.Linq;

namespace Transactions.Domain;

public enum TransactionStatus
{
    Draft = 0,
    Submitted = 1,
    Completed = 2,
    Cancelled = 3
}

public sealed class Transaction
{
    // Backing field (EF will use it)
    private readonly List<TransactionItem> _items = new();

    public Guid Id { get; private set; }
    public TransactionStatus Status { get; private set; }
    public string Currency { get; private set; } = "EGP";

    // IMPORTANT: return the list itself (not AsReadOnly wrapper)
    public IReadOnlyCollection<TransactionItem> Items => _items;

    public decimal TotalAmount => _items.Sum(i => i.UnitPrice * i.Quantity);
    public Guid? PaymentId { get; private set; }

    private Transaction() { } // EF

    public Transaction(Guid id, string currency)
    {
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency required.");
        Id = id;
        Currency = currency.Trim();
        Status = TransactionStatus.Draft;
    }

    public void AddItem(string name, decimal unitPrice, int quantity)
    {
        EnsureDraft();
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Item name required.");
        if (unitPrice <= 0) throw new ArgumentException("Unit price must be > 0.");
        if (quantity <= 0) throw new ArgumentException("Quantity must be > 0.");

        _items.Add(new TransactionItem(
            id: Guid.NewGuid(),
            transactionId: Id,
            name: name.Trim(),
            unitPrice: unitPrice,
            quantity: quantity
        ));
    }

    public TransactionSubmittedDomainEvent Submit()
    {
        EnsureDraft();
        if (_items.Count == 0) throw new InvalidOperationException("Cannot submit empty transaction.");
        if (TotalAmount <= 0) throw new InvalidOperationException("Cannot submit transaction with zero total.");

        Status = TransactionStatus.Submitted;
        return new TransactionSubmittedDomainEvent(Id, TotalAmount, Currency, DateTimeOffset.UtcNow);
    }

    public void Cancel()
    {
        if (Status == TransactionStatus.Completed)
            throw new InvalidOperationException("Completed transaction cannot be cancelled.");

        if (Status == TransactionStatus.Cancelled)
            return;

        if (Status == TransactionStatus.Submitted && PaymentId is not null)
            throw new InvalidOperationException("Cannot cancel after payment confirmed.");

        Status = TransactionStatus.Cancelled;
    }

    public void MarkPaymentConfirmed(Guid paymentId)
    {
        if (Status == TransactionStatus.Cancelled)
            throw new InvalidOperationException("Cancelled transaction cannot be completed.");

        if (Status != TransactionStatus.Submitted)
            throw new InvalidOperationException("Payment confirmation requires Submitted status.");

        PaymentId = paymentId;
        Status = TransactionStatus.Completed;
    }

    public void MarkPaymentFailed()
    {
        if (Status != TransactionStatus.Submitted) return;
    }

    private void EnsureDraft()
    {
        if (Status != TransactionStatus.Draft)
            throw new InvalidOperationException("Only Draft transaction can be modified.");
    }
}

public sealed class TransactionItem
{
    public Guid Id { get; private set; }
    public Guid TransactionId { get; private set; }
    public string Name { get; private set; } = default!;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    private TransactionItem() { } // EF

    public TransactionItem(Guid id, Guid transactionId, string name, decimal unitPrice, int quantity)
    {
        Id = id;
        TransactionId = transactionId;
        Name = name;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}

public sealed record TransactionSubmittedDomainEvent(
    Guid TransactionId, decimal TotalAmount, string Currency, DateTimeOffset SubmittedAtUtc);