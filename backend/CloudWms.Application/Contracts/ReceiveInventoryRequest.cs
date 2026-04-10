namespace CloudWms.Application.Contracts;

public sealed record ReceiveInventoryRequest(
    string UserId,
    string SkuCode,
    string TargetBinCode,
    int Quantity,
    string? BatchId,
    DateTimeOffset? ArrivalDate,
    bool IsBlindReceipt);
