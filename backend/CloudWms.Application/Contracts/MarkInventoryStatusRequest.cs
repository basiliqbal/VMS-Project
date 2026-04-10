using CloudWms.Domain.Enums;

namespace CloudWms.Application.Contracts;

public sealed record MarkInventoryStatusRequest(
    string UserId,
    string LicensePlateNumber,
    InventoryStatus Status);
