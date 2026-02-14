namespace Payments.Application;

public interface IPaymentRepository
{
    Task<Payments.Domain.Payment?> Get(Guid id, CancellationToken ct);
    Task<Payments.Domain.Payment?> GetByTransactionId(Guid transactionId, CancellationToken ct);
    Task Add(Payments.Domain.Payment p, CancellationToken ct);
    Task SaveChanges(CancellationToken ct);
}

public interface IOutbox
{
    void Add<T>(T message, string correlationId) where T : class;
}