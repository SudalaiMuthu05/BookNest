using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookNest.Api;

public sealed class DesignTimeDatabase : IDesignTimeDbContextFactory<Database>
{
    public Database CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__BookNest")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=BookNestDB;Trusted_Connection=True;TrustServerCertificate=True";
        return new Database(new DbContextOptionsBuilder<Database>().UseSqlServer(connection).Options);
    }
}
