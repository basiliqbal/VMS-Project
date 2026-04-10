namespace CloudWms.Application.Contracts;

public sealed record TransferInventoryRequest(
    string UserId,
    string SkuCode,
    string SourceBinCode,
    string TargetBinCode,
    int Quantity);
