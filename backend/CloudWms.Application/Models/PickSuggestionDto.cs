namespace CloudWms.Application.Models;

public sealed record PickSuggestionDto(
    string SkuCode,
    int RequestedQuantity,
    int AllocatedQuantity,
    bool IsComplete,
    IReadOnlyList<PickSuggestionLineDto> Lines,
    string? BlockingReason);

public sealed record PickSuggestionLineDto(
    string BinCode,
    string LicensePlateNumber,
    string BatchId,
    DateTimeOffset ArrivalDate,
    int QuantityToPick);
