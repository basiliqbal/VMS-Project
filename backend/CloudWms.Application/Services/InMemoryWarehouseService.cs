using CloudWms.Application.Contracts;
using CloudWms.Application.Models;
using CloudWms.Domain.Entities;
using CloudWms.Domain.Enums;

namespace CloudWms.Application.Services;

public sealed class InMemoryWarehouseService : IWarehouseService
{
    private readonly List<Sku> _skus;
    private readonly List<StorageBin> _bins;
    private readonly List<InventoryLot> _lots;
    private readonly List<AuditEntry> _auditTrail;
    private readonly Lock _lock = new();

    public InMemoryWarehouseService()
    {
        _skus = SeedData.CreateSkus();
        _bins = SeedData.CreateBins();
        _lots = SeedData.CreateLots(_skus, _bins);
        _auditTrail = SeedData.CreateAuditTrail(_lots);
    }

    public DashboardSummaryDto GetDashboardSummary()
    {
        lock (_lock)
        {
            var oldestLots = _lots
                .Where(lot => lot.Status == InventoryStatus.Active && lot.QuantityOnHand > 0)
                .OrderBy(lot => lot.ArrivalDate)
                .Take(5)
                .Select(MapLot)
                .ToArray();

            return new DashboardSummaryDto(
                ActiveLots: _lots.Count(lot => lot.Status == InventoryStatus.Active && lot.QuantityOnHand > 0),
                DamagedLots: _lots.Count(lot => lot.Status == InventoryStatus.Damaged && lot.QuantityOnHand > 0),
                QuarantinedLots: _lots.Count(lot => lot.Status == InventoryStatus.Quarantined && lot.QuantityOnHand > 0),
                AvailableUnits: _lots.Where(lot => lot.Status == InventoryStatus.Active).Sum(lot => lot.QuantityOnHand),
                TotalUnits: _lots.Sum(lot => lot.QuantityOnHand),
                OpenAuditEvents: _auditTrail.Count,
                OldestActiveLots: oldestLots);
        }
    }

    public IReadOnlyList<InventoryLotDto> GetInventory()
    {
        lock (_lock)
        {
            return _lots
                .OrderBy(lot => lot.ArrivalDate)
                .Select(MapLot)
                .ToArray();
        }
    }

    public IReadOnlyList<AuditEntry> GetAuditTrail()
    {
        lock (_lock)
        {
            return _auditTrail
                .OrderByDescending(entry => entry.OccurredAt)
                .ToArray();
        }
    }

    public InventoryLotDto ReceiveInventory(ReceiveInventoryRequest request)
    {
        if (request.Quantity <= 0)
        {
            throw new InvalidOperationException("Receipt quantity must be greater than zero.");
        }

        lock (_lock)
        {
            var sku = FindSku(request.SkuCode);
            var targetBin = FindBin(request.TargetBinCode);

            var lot = new InventoryLot
            {
                SkuId = sku.Id,
                BinId = targetBin.Id,
                LicensePlateNumber = $"LPN-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}",
                BatchId = string.IsNullOrWhiteSpace(request.BatchId)
                    ? $"BATCH-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}"
                    : request.BatchId,
                ArrivalDate = request.ArrivalDate ?? DateTimeOffset.UtcNow,
                QuantityOnHand = request.Quantity,
                Status = InventoryStatus.Active
            };

            _lots.Add(lot);
            AddAudit(request.UserId, "ReceiveInventory", "InventoryLot", lot.Id.ToString(), $"BlindReceipt={request.IsBlindReceipt}; Bin={targetBin.BinCode}; Qty={request.Quantity}");
            return MapLot(lot);
        }
    }

    public InventoryLotDto TransferInventory(TransferInventoryRequest request)
    {
        if (request.Quantity <= 0)
        {
            throw new InvalidOperationException("Transfer quantity must be greater than zero.");
        }

        lock (_lock)
        {
            var sku = FindSku(request.SkuCode);
            var sourceBin = FindBin(request.SourceBinCode);
            var targetBin = FindBin(request.TargetBinCode);

            var lot = _lots.FirstOrDefault(candidate =>
                candidate.SkuId == sku.Id &&
                candidate.BinId == sourceBin.Id &&
                candidate.Status == InventoryStatus.Active &&
                candidate.QuantityOnHand >= request.Quantity);

            if (lot is null)
            {
                throw new InvalidOperationException("No active inventory lot with sufficient quantity was found in the source bin.");
            }

            lot.BinId = targetBin.Id;
            AddAudit(request.UserId, "TransferInventory", "InventoryLot", lot.Id.ToString(), $"From={sourceBin.BinCode}; To={targetBin.BinCode}; Qty={request.Quantity}");
            return MapLot(lot);
        }
    }

    public InventoryLotDto MarkInventoryStatus(MarkInventoryStatusRequest request)
    {
        lock (_lock)
        {
            var lot = _lots.FirstOrDefault(candidate => candidate.LicensePlateNumber.Equals(request.LicensePlateNumber, StringComparison.OrdinalIgnoreCase));
            if (lot is null)
            {
                throw new InvalidOperationException($"Inventory lot '{request.LicensePlateNumber}' was not found.");
            }

            lot.Status = request.Status;

            if (request.Status is InventoryStatus.Damaged or InventoryStatus.Quarantined)
            {
                var quarantineBin = _bins.First(bin => bin.IsQuarantine);
                lot.BinId = quarantineBin.Id;
            }

            AddAudit(request.UserId, "MarkInventoryStatus", "InventoryLot", lot.Id.ToString(), $"LPN={lot.LicensePlateNumber}; Status={request.Status}");
            return MapLot(lot);
        }
    }

    public PickSuggestionDto GetPickSuggestion(PickRequest request)
    {
        if (request.Quantity <= 0)
        {
            throw new InvalidOperationException("Pick quantity must be greater than zero.");
        }

        lock (_lock)
        {
            var sku = FindSku(request.SkuCode);
            var eligibleLots = _lots
                .Where(lot => lot.SkuId == sku.Id && lot.Status == InventoryStatus.Active && lot.QuantityOnHand > 0)
                .Join(
                    _bins.Where(bin => bin.IsPickable && !bin.IsQuarantine),
                    lot => lot.BinId,
                    bin => bin.Id,
                    (lot, bin) => new { Lot = lot, Bin = bin })
                .OrderBy(entry => entry.Lot.ArrivalDate)
                .ThenBy(entry => entry.Lot.BatchId)
                .ToList();

            if (eligibleLots.Count == 0)
            {
                return new PickSuggestionDto(
                    sku.Code,
                    request.Quantity,
                    0,
                    false,
                    [],
                    "No active stock is available in a pickable bin.");
            }

            var remaining = request.Quantity;
            var lines = new List<PickSuggestionLineDto>();

            foreach (var candidate in eligibleLots)
            {
                if (remaining == 0)
                {
                    break;
                }

                var allocated = Math.Min(candidate.Lot.QuantityOnHand, remaining);
                lines.Add(new PickSuggestionLineDto(
                    candidate.Bin.BinCode,
                    candidate.Lot.LicensePlateNumber,
                    candidate.Lot.BatchId,
                    candidate.Lot.ArrivalDate,
                    allocated));
                remaining -= allocated;
            }

            return new PickSuggestionDto(
                sku.Code,
                request.Quantity,
                request.Quantity - remaining,
                remaining == 0,
                lines,
                remaining == 0 ? null : "Insufficient FIFO-eligible stock to fully satisfy the request.");
        }
    }

    private InventoryLotDto MapLot(InventoryLot lot)
    {
        var sku = _skus.First(item => item.Id == lot.SkuId);
        var bin = _bins.First(item => item.Id == lot.BinId);

        return new InventoryLotDto(
            sku.Code,
            sku.Name,
            bin.BinCode,
            lot.LicensePlateNumber,
            lot.BatchId,
            lot.ArrivalDate,
            lot.QuantityOnHand,
            lot.Status,
            bin.IsPickable);
    }

    private Sku FindSku(string skuCode) =>
        _skus.FirstOrDefault(item => item.Code.Equals(skuCode, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"SKU '{skuCode}' was not found.");

    private StorageBin FindBin(string binCode) =>
        _bins.FirstOrDefault(item => item.BinCode.Equals(binCode, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"Bin '{binCode}' was not found.");

    private void AddAudit(string userId, string action, string entityType, string entityId, string details)
    {
        _auditTrail.Add(new AuditEntry
        {
            Id = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details
        });
    }
}
