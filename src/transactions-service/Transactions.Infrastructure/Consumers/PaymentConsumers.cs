using MassTransit;
using Microsoft.Extensions.Logging;
using Contracts.Events;
using Microsoft.EntityFrameworkCore;
namespace Transactions.Infrastructure.Consumers;

public sealed class PaymentConfirmedConsumer : IConsumer<Contracts.Events.PaymentConfirmedV1>
{
    private readonly TransactionsDbContext _db;
    private readonly IInbox _inbox;
    private readonly ILogger<PaymentConfirmedConsumer> _logger;

    public PaymentConfirmedConsumer(TransactionsDbContext db, IInbox inbox, ILogger<PaymentConfirmedConsumer> logger)
    {
        _db = db; _inbox = inbox; _logger = logger;
    }

    public async Task Consume(ConsumeContext<Contracts.Events.PaymentConfirmedV1> context)
    {
        var msgId = context.MessageId ?? Guid.NewGuid();
        if (await _inbox.AlreadyProcessed(msgId, context.CancellationToken))
        {
            _logger.LogInformation("Duplicate PaymentConfirmed ignored. MessageId={MessageId}", msgId);
            return;
        }

        var tx = await _db.Transactions.FindAsync(new object[] { context.Message.TransactionId }, context.CancellationToken);
        if (tx is not null)
        {
            tx.MarkPaymentConfirmed(context.Message.PaymentId);
            await _db.SaveChangesAsync(context.CancellationToken);
        }

        await _inbox.MarkProcessed(msgId, context.CancellationToken);
    }
}

public sealed class PaymentFailedConsumer : IConsumer<Contracts.Events.PaymentFailedV1>
{
    private readonly TransactionsDbContext _db;
    private readonly IInbox _inbox;

    public PaymentFailedConsumer(TransactionsDbContext db, IInbox inbox)
    {
        _db = db; _inbox = inbox;
    }

    public async Task Consume(ConsumeContext<Contracts.Events.PaymentFailedV1> context)
    {
        var msgId = context.MessageId ?? Guid.NewGuid();
        if (await _inbox.AlreadyProcessed(msgId, context.CancellationToken))
            return;

        var tx = await _db.Transactions.FindAsync(new object[] { context.Message.TransactionId }, context.CancellationToken);
        tx?.MarkPaymentFailed();
        await _db.SaveChangesAsync(context.CancellationToken);

        await _inbox.MarkProcessed(msgId, context.CancellationToken);
    }
}