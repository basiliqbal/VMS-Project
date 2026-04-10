export type InventoryStatus = "Active" | "Damaged" | "Quarantined";

export interface InventoryLot {
  skuCode: string;
  skuName: string;
  binCode: string;
  licensePlateNumber: string;
  batchId: string;
  arrivalDate: string;
  quantityOnHand: number;
  status: InventoryStatus;
  isPickable: boolean;
}

export interface DashboardSummary {
  activeLots: number;
  damagedLots: number;
  quarantinedLots: number;
  availableUnits: number;
  totalUnits: number;
  openAuditEvents: number;
  oldestActiveLots: InventoryLot[];
}

export interface PickSuggestionLine {
  binCode: string;
  licensePlateNumber: string;
  batchId: string;
  arrivalDate: string;
  quantityToPick: number;
}

export interface PickSuggestion {
  skuCode: string;
  requestedQuantity: number;
  allocatedQuantity: number;
  isComplete: boolean;
  lines: PickSuggestionLine[];
  blockingReason: string | null;
}

export interface AuditEntry {
  id: string;
  occurredAt: string;
  userId: string;
  action: string;
  entityType: string;
  entityId: string;
  details: string;
}
