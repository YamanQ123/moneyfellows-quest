using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Payments.Infrastructure;

public sealed class PaymentsDbContextFactory : IDesignTimeDbContextFactory<PaymentsDbContext>
{
    public PaymentsDbContext CreateDbContext(string[] args)
    {
        var cs =
            Environment.GetEnvironmentVariable("ConnectionStrings__db")
            ?? "Host=localhost;Port=5432;Database=moneyfellows;Username=postgres;Password=postgres";

        var opt = new DbContextOptionsBuilder<PaymentsDbContext>()
            .UseNpgsql(cs)
            .Options;

        return new PaymentsDbContext(opt);
    }
}