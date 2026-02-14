using Serilog.Context;

public sealed class CorrelationIdMiddleware : IMiddleware
{
    public const string Header = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var cid = context.Request.Headers.TryGetValue(Header, out var v) && !string.IsNullOrWhiteSpace(v)
            ? v.ToString()
            : Guid.NewGuid().ToString("N");

        context.Items[Header] = cid;
        context.Response.Headers[Header] = cid;

        using (LogContext.PushProperty("CorrelationId", cid))
        {
            await next(context);
        }
    }
}

public static class CorrelationExtensions
{
    public static string CorrelationId(this HttpContext ctx) =>
        (ctx.Items[CorrelationIdMiddleware.Header] as string) ?? "unknown";
}