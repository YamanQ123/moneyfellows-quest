using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payments.Application;
using Payments.Infrastructure;
using Payments.Infrastructure.Consumers;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) =>
{
    lc.MinimumLevel.Information();
    lc.WriteTo.Console();
});

builder.Services.AddScoped<CorrelationIdMiddleware>();

builder.Services.AddDbContext<PaymentsDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("db")));

builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IOutbox, EfOutbox>();
builder.Services.AddScoped<IInbox, EfInbox>();

builder.Services.AddScoped<StartPayment>();
builder.Services.AddScoped<ConfirmPayment>();
builder.Services.AddScoped<FailPayment>();

builder.Services.AddHostedService<OutboxPublisher>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<TransactionSubmittedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration["Rabbit:Host"], "/", h =>
        {
            h.Username(builder.Configuration["Rabbit:User"]);
            h.Password(builder.Configuration["Rabbit:Pass"]);
        });

        cfg.ReceiveEndpoint("payments.transaction-submitted", e =>
        {
            e.ConfigureConsumer<TransactionSubmittedConsumer>(context);
            e.UseMessageRetry(r => r.Intervals(1000, 3000, 10000));
        });
    });
});

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("db")!);

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Payments.Infrastructure.PaymentsDbContext>();
    await db.Database.MigrateAsync();
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Payments.Infrastructure.PaymentsDbContext>();
    await db.Database.MigrateAsync();
}
app.UseMiddleware<CorrelationIdMiddleware>();

// Auto migrate
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
    await db.Database.MigrateAsync();
}

app.MapHealthChecks("/health");

// Helpful query endpoints
app.MapGet("/payments/by-transaction/{transactionId:guid}", async (Guid transactionId, PaymentsDbContext db, CancellationToken ct) =>
{
    var p = await db.Payments.FirstOrDefaultAsync(x => x.TransactionId == transactionId, ct);
    return p is null ? Results.NotFound() : Results.Ok(new { paymentId = p.Id, p.Status, p.Amount, p.Currency });
});

// Required endpoints
app.MapPost("/payments/start", async (StartPayment uc, HttpContext ctx, StartPaymentRequest req, CancellationToken ct) =>
{
    var cid = ctx.CorrelationId();
    var id = await uc.Handle(req.TransactionId, req.Amount, req.Currency, ct);
    return Results.Json(new { paymentId = id, correlationId = cid }, statusCode: StatusCodes.Status202Accepted);
});

app.MapPost("/payments/{id:guid}/confirm", async (ConfirmPayment uc, HttpContext ctx, Guid id, CancellationToken ct) =>
{
    var cid = ctx.CorrelationId();
    await uc.Handle(id, cid, ct);
    return Results.Json(new { correlationId = cid }, statusCode: StatusCodes.Status202Accepted);
});

app.MapPost("/payments/{id:guid}/fail", async (FailPayment uc, HttpContext ctx, Guid id, FailPaymentRequest req, CancellationToken ct) =>
{
    var cid = ctx.CorrelationId();
    await uc.Handle(id, req.Reason, cid, ct);
    return Results.Json(new { correlationId = cid }, statusCode: StatusCodes.Status202Accepted);
});

app.Run();

record StartPaymentRequest(Guid TransactionId, decimal Amount, string Currency);
record FailPaymentRequest(string Reason);