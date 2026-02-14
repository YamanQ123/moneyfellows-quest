using MassTransit;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Transactions.Application;
using Transactions.Infrastructure;
using Transactions.Infrastructure.Consumers;
using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) =>
{
    lc.MinimumLevel.Information();
    lc.WriteTo.Console();
});

builder.Services.AddScoped<CorrelationIdMiddleware>();

builder.Services.AddDbContext<TransactionsDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("db")));

builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<IOutbox, EfOutbox>();
builder.Services.AddScoped<IInbox, EfInbox>();

builder.Services.AddScoped<CreateTransaction>();
builder.Services.AddScoped<AddTransactionItem>();
builder.Services.AddScoped<SubmitTransaction>();
builder.Services.AddScoped<CancelTransaction>();

builder.Services.AddHostedService<OutboxPublisher>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<PaymentConfirmedConsumer>();
    x.AddConsumer<PaymentFailedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration["Rabbit:Host"], "/", h =>
        {
            h.Username(builder.Configuration["Rabbit:User"]);
            h.Password(builder.Configuration["Rabbit:Pass"]);
        });

        cfg.ReceiveEndpoint("transactions.payment-events", e =>
        {
            e.ConfigureConsumer<PaymentConfirmedConsumer>(context);
            e.ConfigureConsumer<PaymentFailedConsumer>(context);

            e.UseMessageRetry(r => r.Intervals(1000, 3000, 10000));
        });
    });
});

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("db")!);

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Transactions.Infrastructure.TransactionsDbContext>();
    await db.Database.MigrateAsync();
}

app.UseMiddleware<CorrelationIdMiddleware>();

// Auto-migrate (simple for challenge)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TransactionsDbContext>();
    await db.Database.MigrateAsync();
}

app.MapHealthChecks("/health");

// Query endpoints (helpful for demo)
app.MapGet("/transactions/{id:guid}", async (Guid id, TransactionsDbContext db, CancellationToken ct) =>
{
    var tx = await db.Transactions.Include(t => t.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
    return tx is null
        ? Results.NotFound()
        : Results.Ok(new { tx.Id, tx.Status, tx.Currency, tx.TotalAmount, tx.PaymentId, Items = tx.Items });
});

app.MapPost("/transactions", async (CreateTransaction uc, HttpContext ctx, CreateTransactionRequest req, CancellationToken ct) =>
{
    var id = await uc.Handle(req.Currency, ct);
    return Results.Created($"/transactions/{id}", new { id, correlationId = ctx.CorrelationId() });
});

app.MapPost("/transactions/{id:guid}/items", async (AddTransactionItem uc, HttpContext ctx, Guid id, AddItemRequest req, CancellationToken ct) =>
{
    var cid = ctx.CorrelationId();
    await uc.Handle(id, req.Name, req.UnitPrice, req.Quantity, ct);
return Results.Json(new { correlationId = cid }, statusCode: StatusCodes.Status202Accepted);});

app.MapPost("/transactions/{id:guid}/submit", async (SubmitTransaction uc, HttpContext ctx, Guid id, CancellationToken ct) =>
{
    var cid = ctx.CorrelationId();
    await uc.Handle(id, cid, ct);
    return Results.Json(new { correlationId = cid }, statusCode: StatusCodes.Status202Accepted);});

app.MapPost("/transactions/{id:guid}/cancel", async (CancelTransaction uc, HttpContext ctx, Guid id, CancellationToken ct) =>
{
    var cid = ctx.CorrelationId();
    await uc.Handle(id, ct);
return Results.Json(new { correlationId = cid }, statusCode: StatusCodes.Status202Accepted);});

app.Run();

record CreateTransactionRequest(string Currency);
record AddItemRequest(string Name, decimal UnitPrice, int Quantity);