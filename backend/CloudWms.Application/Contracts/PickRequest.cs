namespace CloudWms.Application.Contracts;

public sealed record PickRequest(
    string UserId,
    string SkuCode,
    int Quantity);
