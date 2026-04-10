namespace CloudWms.Domain.Entities;

public sealed class StorageBin
{
    public Guid Id { get; set; }
    public string WarehouseCode { get; set; } = string.Empty;
    public string ZoneCode { get; set; } = string.Empty;
    public string BinCode { get; set; } = string.Empty;
    public bool IsPickable { get; set; }
    public bool IsQuarantine { get; set; }
}
