using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Transactions.Application;

namespace Transactions.Infrastructure;

public sealed class TransactionRepository : ITransactionRepository
{
    private readonly TransactionsDbContext _db;
    public TransactionRepository(TransactionsDbContext db) => _db = db;

    public Task<Transactions.Domain.Transaction?> Get(Guid id, CancellationToken ct) =>
        _db.Transactions.Include(t => t.Items).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task Add(Transactions.Domain.Transaction tx, CancellationToken ct) =>
        _db.Transactions.AddAsync(tx, ct).AsTask();

    public Task SaveChanges(CancellationToken ct) => _db.SaveChangesAsync(ct);
}

public sealed class EfOutbox : IOutbox
{
    private readonly TransactionsDbContext _db;
    public EfOutbox(TransactionsDbContext db) => _db = db;

    public void Add<T>(T message, string correlationId) where T : class
    {
        _db.Outbox.Add(new OutboxMessage
        {
            Type = typeof(T).AssemblyQualifiedName!,
            Payload = JsonSerializer.Serialize(message),
            CorrelationId = correlationId
        });
    }
}