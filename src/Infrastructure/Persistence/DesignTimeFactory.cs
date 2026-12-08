using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Persistence;

// Used only by `dotnet ef migrations` — production target is SQL Server.
public class DesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var conn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost,1433;Database=BountyHubDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True";
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(conn).Options;
        return new AppDbContext(opt);
    }
}
