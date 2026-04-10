using CloudWms.Application.Services;
using Microsoft.EntityFrameworkCore;

namespace CloudWms.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(CloudWmsDbContext dbContext, CancellationToken cancellationToken = default)
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        if (await dbContext.Skus.AnyAsync(cancellationToken))
        {
            return;
        }

        var skus = SeedData.CreateSkus();
        var bins = SeedData.CreateBins();
        var lots = SeedData.CreateLots(skus, bins);
        var auditEntries = SeedData.CreateAuditTrail(lots);

        await dbContext.Skus.AddRangeAsync(skus, cancellationToken);
        await dbContext.StorageBins.AddRangeAsync(bins, cancellationToken);
        await dbContext.InventoryLots.AddRangeAsync(lots, cancellationToken);
        await dbContext.AuditEntries.AddRangeAsync(auditEntries, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
