namespace Payments.Domain;

public enum PaymentStatus
{
    Started = 0,
    Confirmed = 1,
    Failed = 2
}

public sealed class Payment
{
    public Guid Id { get; private set; }
    public Guid TransactionId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "EGP";
    public PaymentStatus Status { get; private set; }

    private Payment() { } // EF

    public Payment(Guid id, Guid transactionId, decimal amount, string currency)
    {
        if (transactionId == Guid.Empty) throw new ArgumentException("TransactionId required.");
        if (amount <= 0) throw new ArgumentException("Amount must be > 0.");
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency required.");

        Id = id;
        TransactionId = transactionId;
        Amount = amount;
        Currency = currency.Trim();
        Status = PaymentStatus.Started;
    }

    public void Confirm()
    {
        if (Status != PaymentStatus.Started)
            throw new InvalidOperationException("Only Started payment can be confirmed.");
        Status = PaymentStatus.Confirmed;
    }

    public void Fail(string reason)
    {
        if (Status != PaymentStatus.Started)
            throw new InvalidOperationException("Only Started payment can be failed.");
        if (string.IsNullOrWhiteSpace(reason)) reason = "Unknown";
        Status = PaymentStatus.Failed;
    }
}