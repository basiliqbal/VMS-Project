namespace CloudWms.Application.Models;

public sealed record DashboardSummaryDto(
    int ActiveLots,
    int DamagedLots,
    int QuarantinedLots,
    int AvailableUnits,
    int TotalUnits,
    int OpenAuditEvents,
    IReadOnlyList<InventoryLotDto> OldestActiveLots);
