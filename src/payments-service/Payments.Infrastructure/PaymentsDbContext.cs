using Microsoft.EntityFrameworkCore;

namespace Payments.Infrastructure;

public sealed class PaymentsDbContext : DbContext
{
    public DbSet<Payments.Domain.Payment> Payments => Set<Payments.Domain.Payment>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<InboxMessage> Inbox => Set<InboxMessage>();

    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payments.Domain.Payment>(b =>
        {
            b.ToTable("payments");
            b.HasKey(x => x.Id);
            b.Property(x => x.Status).HasConversion<int>();
            b.Property(x => x.Currency).HasMaxLength(8);
            b.Property(x => x.Amount).HasColumnType("numeric(18,2)");
            b.HasIndex(x => x.TransactionId).IsUnique();
        });

        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.ToTable("payments_outbox_messages");
            b.HasKey(x => x.Id);
            b.Property(x => x.Type).HasMaxLength(500);
            b.Property(x => x.Payload).HasColumnType("jsonb");
            b.Property(x => x.CorrelationId).HasMaxLength(100);
            b.HasIndex(x => x.ProcessedAtUtc);
        });

        modelBuilder.Entity<InboxMessage>(b =>
        {
            b.ToTable("payments_inbox_messages");
            b.HasKey(x => x.MessageId);
        });
    }
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = default!;
    public string Payload { get; set; } = default!;
    public string CorrelationId { get; set; } = default!;
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}

public sealed class InboxMessage
{
    public Guid MessageId { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}