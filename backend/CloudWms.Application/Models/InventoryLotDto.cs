using CloudWms.Domain.Enums;

namespace CloudWms.Application.Models;

public sealed record InventoryLotDto(
    string SkuCode,
    string SkuName,
    string BinCode,
    string LicensePlateNumber,
    string BatchId,
    DateTimeOffset ArrivalDate,
    int QuantityOnHand,
    InventoryStatus Status,
    bool IsPickable);
