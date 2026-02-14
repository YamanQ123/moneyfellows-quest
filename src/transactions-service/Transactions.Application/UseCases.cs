using Contracts.Events;

namespace Transactions.Application;

public sealed class CreateTransaction
{
    private readonly ITransactionRepository _repo;
    public CreateTransaction(ITransactionRepository repo) => _repo = repo;

    public async Task<Guid> Handle(string currency, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var tx = new Transactions.Domain.Transaction(id, currency);
        await _repo.Add(tx, ct);
        await _repo.SaveChanges(ct);
        return id;
    }
}

public sealed class AddTransactionItem
{
    private readonly ITransactionRepository _repo;
    public AddTransactionItem(ITransactionRepository repo) => _repo = repo;

    public async Task Handle(Guid transactionId, string name, decimal unitPrice, int quantity, CancellationToken ct)
    {
        var tx = await _repo.Get(transactionId, ct) ?? throw new KeyNotFoundException("Transaction not found.");
        tx.AddItem(name, unitPrice, quantity);
        await _repo.SaveChanges(ct);
    }
}

public sealed class SubmitTransaction
{
    private readonly ITransactionRepository _repo;
    private readonly IOutbox _outbox;

    public SubmitTransaction(ITransactionRepository repo, IOutbox outbox)
    {
        _repo = repo;
        _outbox = outbox;
    }

public async Task Handle(Guid transactionId, string correlationId, CancellationToken ct)
{
    var tx = await _repo.Get(transactionId, ct) ?? throw new KeyNotFoundException("Transaction not found.");
    var ev = tx.Submit();

    _outbox.Add(new Contracts.Events.TransactionSubmittedV1(
        ev.TransactionId, ev.TotalAmount, ev.Currency, ev.SubmittedAtUtc
    ), correlationId); // <-- MUST be the string

    await _repo.SaveChanges(ct);
}
}

public sealed class CancelTransaction
{
    private readonly ITransactionRepository _repo;
    public CancelTransaction(ITransactionRepository repo) => _repo = repo;

    public async Task Handle(Guid transactionId, CancellationToken ct)
    {
        var tx = await _repo.Get(transactionId, ct) ?? throw new KeyNotFoundException("Transaction not found.");
        tx.Cancel();
        await _repo.SaveChanges(ct);
    }
}