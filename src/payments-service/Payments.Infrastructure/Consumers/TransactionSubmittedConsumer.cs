using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Payments.Infrastructure.Consumers;

public sealed class TransactionSubmittedConsumer : IConsumer<Contracts.Events.TransactionSubmittedV1>
{
    private readonly PaymentsDbContext _db;
    private readonly Payments.Infrastructure.IInbox _inbox;

    public TransactionSubmittedConsumer(PaymentsDbContext db, Payments.Infrastructure.IInbox inbox)
    {
        _db = db; _inbox = inbox;
    }

    public async Task Consume(ConsumeContext<Contracts.Events.TransactionSubmittedV1> context)
    {
        var msgId = context.MessageId ?? Guid.NewGuid();
        if (await _inbox.AlreadyProcessed(msgId, context.CancellationToken))
            return;

        var existing = await _db.Payments
            .FirstOrDefaultAsync(p => p.TransactionId == context.Message.TransactionId, context.CancellationToken);

        if (existing is null)
        {
            var payment = new Payments.Domain.Payment(
                Guid.NewGuid(),
                context.Message.TransactionId,
                context.Message.TotalAmount,
                context.Message.Currency);

            _db.Payments.Add(payment);
            await _db.SaveChangesAsync(context.CancellationToken);
        }

        await _inbox.MarkProcessed(msgId, context.CancellationToken);
    }
}