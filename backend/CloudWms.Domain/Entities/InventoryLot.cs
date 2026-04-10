using CloudWms.Domain.Enums;

namespace CloudWms.Domain.Entities;

public sealed class InventoryLot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SkuId { get; set; }
    public Guid BinId { get; set; }
    public string LicensePlateNumber { get; set; } = string.Empty;
    public string BatchId { get; set; } = string.Empty;
    public DateTimeOffset ArrivalDate { get; set; }
    public int QuantityOnHand { get; set; }
    public InventoryStatus Status { get; set; }
}
