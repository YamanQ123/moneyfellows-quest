using Microsoft.EntityFrameworkCore;
using Payments.Application;
using System.Text.Json;

namespace Payments.Infrastructure;

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly PaymentsDbContext _db;
    public PaymentRepository(PaymentsDbContext db) => _db = db;

    public Task<Payments.Domain.Payment?> Get(Guid id, CancellationToken ct) =>
        _db.Payments.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<Payments.Domain.Payment?> GetByTransactionId(Guid transactionId, CancellationToken ct) =>
        _db.Payments.FirstOrDefaultAsync(x => x.TransactionId == transactionId, ct);

    public Task Add(Payments.Domain.Payment p, CancellationToken ct) =>
        _db.Payments.AddAsync(p, ct).AsTask();

    public Task SaveChanges(CancellationToken ct) => _db.SaveChangesAsync(ct);
}

public sealed class EfOutbox : IOutbox
{
    private readonly PaymentsDbContext _db;
    public EfOutbox(PaymentsDbContext db) => _db = db;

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