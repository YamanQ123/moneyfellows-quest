using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Transactions.Infrastructure;

public sealed class TransactionsDbContextFactory : IDesignTimeDbContextFactory<TransactionsDbContext>
{
    public TransactionsDbContext CreateDbContext(string[] args)
    {
        var cs =
            Environment.GetEnvironmentVariable("ConnectionStrings__db")
            ?? "Host=localhost;Port=5432;Database=moneyfellows;Username=postgres;Password=postgres";

        var opt = new DbContextOptionsBuilder<TransactionsDbContext>()
            .UseNpgsql(cs)
            .Options;

        return new TransactionsDbContext(opt);
    }
}