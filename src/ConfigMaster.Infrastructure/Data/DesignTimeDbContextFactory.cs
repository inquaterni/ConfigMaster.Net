using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ConfigMaster.Infrastructure.Data;

/// <summary>
/// Used by `dotnet ef` at design time. The runtime app configures the context
/// from appsettings.json instead.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=App_Data/configmaster.db")
            .Options;

        return new AppDbContext(options);
    }
}
