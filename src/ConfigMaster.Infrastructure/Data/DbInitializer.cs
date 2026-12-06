using Microsoft.EntityFrameworkCore;

namespace ConfigMaster.Infrastructure.Data;

public static class DbInitializer
{
    /// <summary>
    /// Applies pending EF Core migrations. Seed data is part of the model via
    /// HasData, so a new database is populated deterministically.
    /// </summary>
    public static async Task InitializeAsync(
        AppDbContext db,
        CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);
    }
}
