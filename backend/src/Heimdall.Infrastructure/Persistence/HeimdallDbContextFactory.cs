using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Heimdall.Infrastructure.Persistence;

public class HeimdallDbContextFactory : IDesignTimeDbContextFactory<HeimdallDbContext>
{
    public HeimdallDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? "Host=localhost;Port=5432;Database=heimdall_dev;Username=heimdall;Password=heimdall_dev";

        var options = new DbContextOptionsBuilder<HeimdallDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new HeimdallDbContext(options);
    }
}
