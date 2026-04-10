using CloudWms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CloudWms.Infrastructure.Persistence;

public sealed class CloudWmsDbContext(DbContextOptions<CloudWmsDbContext> options) : DbContext(options)
{
    public DbSet<Sku> Skus => Set<Sku>();
    public DbSet<StorageBin> StorageBins => Set<StorageBin>();
    public DbSet<InventoryLot> InventoryLots => Set<InventoryLot>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Sku>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(64);
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Barcode).HasMaxLength(64);
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(16);
        });

        modelBuilder.Entity<StorageBin>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.BinCode).IsUnique();
            entity.Property(x => x.WarehouseCode).HasMaxLength(16);
            entity.Property(x => x.ZoneCode).HasMaxLength(16);
            entity.Property(x => x.BinCode).HasMaxLength(64);
        });

        modelBuilder.Entity<InventoryLot>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.LicensePlateNumber).IsUnique();
            entity.Property(x => x.LicensePlateNumber).HasMaxLength(64);
            entity.Property(x => x.BatchId).HasMaxLength(64);
        });

        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UserId).HasMaxLength(64);
            entity.Property(x => x.Action).HasMaxLength(64);
            entity.Property(x => x.EntityType).HasMaxLength(64);
            entity.Property(x => x.EntityId).HasMaxLength(128);
        });
    }
}
