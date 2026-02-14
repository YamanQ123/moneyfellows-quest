namespace Contracts.Events;

public static class MessageHeaders
{
    public const string CorrelationId = "x-correlation-id";
}

public record TransactionSubmittedV1(
    Guid TransactionId,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset SubmittedAtUtc);

public record PaymentConfirmedV1(
    Guid PaymentId,
    Guid TransactionId,
    DateTimeOffset ConfirmedAtUtc);

public record PaymentFailedV1(
    Guid PaymentId,
    Guid TransactionId,
    string Reason,
    DateTimeOffset FailedAtUtc);