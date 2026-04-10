using CloudWms.Application.Contracts;
using CloudWms.Application.Models;
using CloudWms.Domain.Entities;

namespace CloudWms.Application.Services;

public interface IWarehouseService
{
    DashboardSummaryDto GetDashboardSummary();
    IReadOnlyList<InventoryLotDto> GetInventory();
    IReadOnlyList<AuditEntry> GetAuditTrail();
    InventoryLotDto ReceiveInventory(ReceiveInventoryRequest request);
    InventoryLotDto TransferInventory(TransferInventoryRequest request);
    InventoryLotDto MarkInventoryStatus(MarkInventoryStatusRequest request);
    PickSuggestionDto GetPickSuggestion(PickRequest request);
}
