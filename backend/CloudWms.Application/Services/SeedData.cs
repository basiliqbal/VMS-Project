using CloudWms.Domain.Entities;
using CloudWms.Domain.Enums;

namespace CloudWms.Application.Services;

internal static class SeedData
{
    public static List<Sku> CreateSkus() =>
    [
        new() { Id = Guid.NewGuid(), Code = "SKU-1001", Name = "Arabica Coffee Beans", Barcode = "0123456789012", UnitOfMeasure = "CASE", UnitWeightKg = 12.4m },
        new() { Id = Guid.NewGuid(), Code = "SKU-2002", Name = "Cold Brew Bottles", Barcode = "1234509876543", UnitOfMeasure = "EACH", UnitWeightKg = 0.75m },
        new() { Id = Guid.NewGuid(), Code = "SKU-3003", Name = "Paper Filter Packs", Barcode = "9988776655443", UnitOfMeasure = "BOX", UnitWeightKg = 0.2m }
    ];

    public static List<StorageBin> CreateBins() =>
    [
        new() { Id = Guid.NewGuid(), WarehouseCode = "DAL", ZoneCode = "RCV", BinCode = "DAL-RCV-01", IsPickable = false, IsQuarantine = false },
        new() { Id = Guid.NewGuid(), WarehouseCode = "DAL", ZoneCode = "PICK", BinCode = "DAL-PICK-01", IsPickable = true, IsQuarantine = false },
        new() { Id = Guid.NewGuid(), WarehouseCode = "DAL", ZoneCode = "PICK", BinCode = "DAL-PICK-02", IsPickable = true, IsQuarantine = false },
        new() { Id = Guid.NewGuid(), WarehouseCode = "DAL", ZoneCode = "QTN", BinCode = "DAL-QTN-01", IsPickable = false, IsQuarantine = true },
        new() { Id = Guid.NewGuid(), WarehouseCode = "ATL", ZoneCode = "PICK", BinCode = "ATL-PICK-01", IsPickable = true, IsQuarantine = false }
    ];

    public static List<InventoryLot> CreateLots(IReadOnlyList<Sku> skus, IReadOnlyList<StorageBin> bins)
    {
        var coffee = skus.First(sku => sku.Code == "SKU-1001");
        var bottles = skus.First(sku => sku.Code == "SKU-2002");
        var filters = skus.First(sku => sku.Code == "SKU-3003");

        return
        [
            new InventoryLot
            {
                SkuId = coffee.Id,
                BinId = bins.First(bin => bin.BinCode == "DAL-PICK-01").Id,
                LicensePlateNumber = "LPN-100001",
                BatchId = "LOT-A1",
                ArrivalDate = DateTimeOffset.UtcNow.AddDays(-14),
                QuantityOnHand = 24,
                Status = InventoryStatus.Active
            },
            new InventoryLot
            {
                SkuId = coffee.Id,
                BinId = bins.First(bin => bin.BinCode == "DAL-PICK-02").Id,
                LicensePlateNumber = "LPN-100002",
                BatchId = "LOT-A2",
                ArrivalDate = DateTimeOffset.UtcNow.AddDays(-7),
                QuantityOnHand = 18,
                Status = InventoryStatus.Active
            },
            new InventoryLot
            {
                SkuId = bottles.Id,
                BinId = bins.First(bin => bin.BinCode == "ATL-PICK-01").Id,
                LicensePlateNumber = "LPN-200001",
                BatchId = "LOT-B1",
                ArrivalDate = DateTimeOffset.UtcNow.AddDays(-4),
                QuantityOnHand = 72,
                Status = InventoryStatus.Active
            },
            new InventoryLot
            {
                SkuId = filters.Id,
                BinId = bins.First(bin => bin.BinCode == "DAL-QTN-01").Id,
                LicensePlateNumber = "LPN-300001",
                BatchId = "LOT-C1",
                ArrivalDate = DateTimeOffset.UtcNow.AddDays(-2),
                QuantityOnHand = 10,
                Status = InventoryStatus.Damaged
            }
        ];
    }

    public static List<AuditEntry> CreateAuditTrail(IReadOnlyList<InventoryLot> lots) =>
    [
        new() { Id = Guid.NewGuid(), OccurredAt = DateTimeOffset.UtcNow.AddHours(-12), UserId = "system", Action = "SeededInventory", EntityType = "InventoryLot", EntityId = lots[0].Id.ToString(), Details = "Initialized starter inventory for FIFO picking demo." },
        new() { Id = Guid.NewGuid(), OccurredAt = DateTimeOffset.UtcNow.AddHours(-6), UserId = "supervisor", Action = "CycleCountAdjustment", EntityType = "InventoryLot", EntityId = lots[1].Id.ToString(), Details = "Adjusted count after morning cycle check." },
        new() { Id = Guid.NewGuid(), OccurredAt = DateTimeOffset.UtcNow.AddHours(-2), UserId = "qa-user", Action = "DamageInspection", EntityType = "InventoryLot", EntityId = lots[3].Id.ToString(), Details = "Moved returned filters into quarantine." }
    ];
}
