namespace Transactions.Application;

public interface ITransactionRepository
{
    Task<Transactions.Domain.Transaction?> Get(Guid id, CancellationToken ct);
    Task Add(Transactions.Domain.Transaction tx, CancellationToken ct);
    Task SaveChanges(CancellationToken ct);
}

public interface IOutbox
{
    void Add<T>(T message, string correlationId) where T : class;
}