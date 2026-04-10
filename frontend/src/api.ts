import type { AuditEntry, DashboardSummary, InventoryLot, PickSuggestion } from "./types";

const API_BASE = "http://localhost:5000/api";

async function readJson<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    headers: {
      "Content-Type": "application/json"
    },
    ...init
  });

  if (!response.ok) {
    const error = await response.json().catch(() => ({ error: "Unknown API error" }));
    throw new Error(error.error ?? "Request failed");
  }

  return response.json() as Promise<T>;
}

export const api = {
  getDashboard: () => readJson<DashboardSummary>("/dashboard"),
  getInventory: () => readJson<InventoryLot[]>("/inventory"),
  getAuditTrail: () => readJson<AuditEntry[]>("/audit-trail"),
  receiveInventory: (payload: {
    userId: string;
    skuCode: string;
    targetBinCode: string;
    quantity: number;
    batchId?: string | null;
    arrivalDate?: string | null;
    isBlindReceipt: boolean;
  }) =>
    readJson<InventoryLot>("/receiving", {
      method: "POST",
      body: JSON.stringify(payload)
    }),
  markInventoryStatus: (payload: {
    userId: string;
    licensePlateNumber: string;
    status: "Damaged" | "Quarantined" | "Active";
  }) =>
    readJson<InventoryLot>("/inventory/status", {
      method: "POST",
      body: JSON.stringify(payload)
    }),
  suggestPick: (skuCode: string, quantity: number) =>
    readJson<PickSuggestion>("/picks/suggest", {
      method: "POST",
      body: JSON.stringify({
        userId: "warehouse-ui",
        skuCode,
        quantity
      })
    })
};
