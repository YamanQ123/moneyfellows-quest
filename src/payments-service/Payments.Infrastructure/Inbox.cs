using Microsoft.EntityFrameworkCore;

namespace Payments.Infrastructure;

public interface IInbox
{
    Task<bool> AlreadyProcessed(Guid messageId, CancellationToken ct);
    Task MarkProcessed(Guid messageId, CancellationToken ct);
}

public sealed class EfInbox : IInbox
{
    private readonly PaymentsDbContext _db;
    public EfInbox(PaymentsDbContext db) => _db = db;

    public Task<bool> AlreadyProcessed(Guid messageId, CancellationToken ct) =>
        _db.Inbox.AnyAsync(x => x.MessageId == messageId, ct);

    public async Task MarkProcessed(Guid messageId, CancellationToken ct)
    {
        _db.Inbox.Add(new InboxMessage { MessageId = messageId });
        await _db.SaveChangesAsync(ct);
    }
}