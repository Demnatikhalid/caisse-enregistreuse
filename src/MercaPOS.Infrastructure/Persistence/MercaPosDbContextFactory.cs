using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MercaPOS.Infrastructure.Persistence;

/// <summary>
/// Fabrique design-time utilisée par les outils EF Core (migrations).
/// </summary>
public sealed class MercaPosDbContextFactory : IDesignTimeDbContextFactory<MercaPosDbContext>
{
    public MercaPosDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MercaPosDbContext>();
        optionsBuilder.UseSqlite("Data Source=mercapos_design.db");
        return new MercaPosDbContext(optionsBuilder.Options);
    }
}
