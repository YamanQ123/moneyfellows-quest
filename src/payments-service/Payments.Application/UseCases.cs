using Contracts.Events;
namespace Payments.Application;

public sealed class StartPayment
{
    private readonly IPaymentRepository _repo;
    public StartPayment(IPaymentRepository repo) => _repo = repo;

    public async Task<Guid> Handle(Guid transactionId, decimal amount, string currency, CancellationToken ct)
    {
        var existing = await _repo.GetByTransactionId(transactionId, ct);
        if (existing is not null) return existing.Id;

        var id = Guid.NewGuid();
        var p = new Payments.Domain.Payment(id, transactionId, amount, currency);
        await _repo.Add(p, ct);
        await _repo.SaveChanges(ct);
        return id;
    }
}

public sealed class ConfirmPayment
{
    private readonly IPaymentRepository _repo;
    private readonly IOutbox _outbox;

    public ConfirmPayment(IPaymentRepository repo, IOutbox outbox)
    {
        _repo = repo; _outbox = outbox;
    }

public async Task Handle(Guid paymentId, string correlationId, CancellationToken ct)
{
    var p = await _repo.Get(paymentId, ct) ?? throw new KeyNotFoundException("Payment not found.");

    p.Confirm();

    _outbox.Add(new PaymentConfirmedV1(
        p.Id,
        p.TransactionId,
        DateTimeOffset.UtcNow
    ), correlationId);

    await _repo.SaveChanges(ct);
}
}

public sealed class FailPayment
{
    private readonly IPaymentRepository _repo;
    private readonly IOutbox _outbox;

    public FailPayment(IPaymentRepository repo, IOutbox outbox)
    {
        _repo = repo; _outbox = outbox;
    }

public async Task Handle(Guid paymentId, string reason, string correlationId, CancellationToken ct)
{
    var p = await _repo.Get(paymentId, ct) ?? throw new KeyNotFoundException("Payment not found.");

    p.Fail(reason);

    _outbox.Add(new PaymentFailedV1(
        p.Id,
        p.TransactionId,
        reason,
        DateTimeOffset.UtcNow
    ), correlationId);

    await _repo.SaveChanges(ct);
}
}