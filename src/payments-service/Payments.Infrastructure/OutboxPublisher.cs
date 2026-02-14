using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection; // IMPORTANT: fixes CreateScope
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Payments.Infrastructure;

public sealed class OutboxPublisher : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(IServiceProvider sp, ILogger<OutboxPublisher> logger)
    {
        _sp = sp; _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
                var publish = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

                var batch = await db.Outbox
                    .Where(x => x.ProcessedAtUtc == null && x.Attempts < 10)
                    .OrderBy(x => x.OccurredAtUtc)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                foreach (var msg in batch)
                {
                    try
                    {
                        var type = Type.GetType(msg.Type, throwOnError: true)!;
                        var obj = JsonSerializer.Deserialize(msg.Payload, type)!;

                        await publish.Publish(obj, type, ctx =>
                        {
                            ctx.Headers.Set(Contracts.Events.MessageHeaders.CorrelationId, msg.CorrelationId);
                            ctx.MessageId = msg.Id;
                        }, stoppingToken);

                        msg.ProcessedAtUtc = DateTimeOffset.UtcNow;
                        msg.LastError = null;
                    }
                    catch (Exception ex)
                    {
                        msg.Attempts++;
                        msg.LastError = ex.Message;
                        _logger.LogError(ex, "Payments outbox publish failed: {OutboxId}", msg.Id);
                    }
                }

                await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payments outbox loop crashed");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}