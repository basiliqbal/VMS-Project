import { FormEvent, useEffect, useRef, useState } from "react";
import { api } from "./api";
import { useScanQueue } from "./hooks/useScanQueue";
import type { AuditEntry, DashboardSummary, InventoryLot, PickSuggestion } from "./types";

const fallbackDashboard: DashboardSummary = {
  activeLots: 0,
  damagedLots: 0,
  quarantinedLots: 0,
  availableUnits: 0,
  totalUnits: 0,
  openAuditEvents: 0,
  oldestActiveLots: []
};

export default function App() {
  const [dashboard, setDashboard] = useState<DashboardSummary>(fallbackDashboard);
  const [inventory, setInventory] = useState<InventoryLot[]>([]);
  const [auditTrail, setAuditTrail] = useState<AuditEntry[]>([]);
  const [pickSuggestion, setPickSuggestion] = useState<PickSuggestion | null>(null);
  const [skuCode, setSkuCode] = useState("SKU-1001");
  const [quantity, setQuantity] = useState(12);
  const [receiveSku, setReceiveSku] = useState("SKU-2002");
  const [receiveBin, setReceiveBin] = useState("DAL-RCV-01");
  const [receiveQty, setReceiveQty] = useState(24);
  const [quarantineLpn, setQuarantineLpn] = useState("LPN-300001");
  const [scanValue, setScanValue] = useState("");
  const [feedback, setFeedback] = useState<string>("Ready for scan");
  const [loading, setLoading] = useState(true);
  const scanInputRef = useRef<HTMLInputElement>(null);
  const { queue, enqueue, clear } = useScanQueue();

  useEffect(() => {
    void refreshData();
  }, []);

  useEffect(() => {
    scanInputRef.current?.focus();
  }, [feedback, pickSuggestion]);

  const handlePickSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    try {
      const suggestion = await api.suggestPick(skuCode, quantity);
      setPickSuggestion(suggestion);
      setFeedback(suggestion.isComplete ? "FIFO path ready" : suggestion.blockingReason ?? "Partial allocation");
      playFeedbackTone(suggestion.isComplete);
    } catch (error) {
      setFeedback(error instanceof Error ? error.message : "Unable to suggest pick");
      playFeedbackTone(false);
    }
  };

  const handleScanCapture = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!scanValue.trim()) {
      return;
    }

    enqueue({
      type: "pick",
      barcode: scanValue.trim()
    });

    setFeedback(`Captured ${scanValue.trim()} for background sync`);
    setScanValue("");
    playFeedbackTone(true);
  };

  const handleReceiveSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    try {
      await api.receiveInventory({
        userId: "receiver-01",
        skuCode: receiveSku,
        targetBinCode: receiveBin,
        quantity: receiveQty,
        batchId: null,
        arrivalDate: null,
        isBlindReceipt: true
      });
      setFeedback(`Receipt posted for ${receiveSku}`);
      playFeedbackTone(true);
      await refreshData();
    } catch (error) {
      setFeedback(error instanceof Error ? error.message : "Unable to receive inventory");
      playFeedbackTone(false);
    }
  };

  const handleQuarantineSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    try {
      await api.markInventoryStatus({
        userId: "qa-user",
        licensePlateNumber: quarantineLpn,
        status: "Quarantined"
      });
      setFeedback(`Moved ${quarantineLpn} to quarantine`);
      playFeedbackTone(true);
      await refreshData();
    } catch (error) {
      setFeedback(error instanceof Error ? error.message : "Unable to update inventory status");
      playFeedbackTone(false);
    }
  };

  async function refreshData() {
    try {
      const [dashboardResponse, inventoryResponse, auditResponse] = await Promise.all([
        api.getDashboard(),
        api.getInventory(),
        api.getAuditTrail()
      ]);

      setDashboard(dashboardResponse);
      setInventory(inventoryResponse);
      setAuditTrail(auditResponse);
    } catch (error) {
      setFeedback(error instanceof Error ? error.message : "Unable to load API");
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="app-shell">
      <section className="hero-frame">
        <div className="hero-card">
          <div>
            <p className="eyebrow">Operations Console</p>
            <h1>Cloud WMS for fast handheld work and clean supervisor visibility.</h1>
            <p className="hero-copy">
              Persistent SQLite storage is now live, FIFO remains enforced, and the workflow
              panels below are tuned for receiving, floor scanning, and quarantine handling.
            </p>
          </div>
          <div className="hero-grid">
            <div className="hero-chip">
              <span>Mode</span>
              <strong>{loading ? "Starting" : "Realtime"}</strong>
            </div>
            <div className="hero-chip">
              <span>Queue</span>
              <strong>{queue.length} offline scans</strong>
            </div>
            <div className="hero-chip">
              <span>API</span>
              <strong>SQLite backed</strong>
            </div>
          </div>
        </div>
        <aside className="signal-card">
          <span className="status-pill">{loading ? "Loading API..." : feedback}</span>
          <p>DataWedge-ready scan field focus stays pinned after every action.</p>
          <p>Legacy keyboard-emulation scanners can keep moving without touching the screen.</p>
        </aside>
      </section>

      <section className="stats-grid">
        <MetricCard label="Active Lots" value={dashboard.activeLots} accent="green" />
        <MetricCard label="Damaged Lots" value={dashboard.damagedLots} accent="amber" />
        <MetricCard label="Quarantine Lots" value={dashboard.quarantinedLots} accent="red" />
        <MetricCard label="Available Units" value={dashboard.availableUnits} accent="blue" />
      </section>

      <section className="workflow-grid">
        <article className="panel">
          <div className="panel-heading">
            <h2>Rapid Scan Capture</h2>
            <span>{queue.length} offline events queued</span>
          </div>
          <form onSubmit={handleScanCapture} className="scan-form">
            <label htmlFor="scanInput">Scan Input</label>
            <input
              id="scanInput"
              ref={scanInputRef}
              value={scanValue}
              onChange={(event) => setScanValue(event.target.value)}
              placeholder="Scan SKU, bin, or LPN"
              autoComplete="off"
            />
            <div className="button-row">
              <button type="submit">Queue Scan</button>
              <button type="button" className="secondary" onClick={clear}>
                Clear Queue
              </button>
            </div>
          </form>
          <ul className="queue-list">
            {queue.slice(-4).reverse().map((item) => (
              <li key={item.id}>
                <strong>{item.barcode}</strong>
                <span>{new Date(item.createdAt).toLocaleString()}</span>
              </li>
            ))}
          </ul>
        </article>

        <article className="panel">
          <div className="panel-heading">
            <h2>Blind Receiving</h2>
            <span>Creates persistent lots and LPNs</span>
          </div>
          <form onSubmit={handleReceiveSubmit} className="pick-form">
            <label htmlFor="receiveSku">SKU Code</label>
            <input id="receiveSku" value={receiveSku} onChange={(event) => setReceiveSku(event.target.value)} />
            <label htmlFor="receiveBin">Target Bin</label>
            <input id="receiveBin" value={receiveBin} onChange={(event) => setReceiveBin(event.target.value)} />
            <label htmlFor="receiveQty">Quantity</label>
            <input
              id="receiveQty"
              type="number"
              min={1}
              value={receiveQty}
              onChange={(event) => setReceiveQty(Number(event.target.value))}
            />
            <button type="submit">Post Receipt</button>
          </form>
        </article>

        <article className="panel">
          <div className="panel-heading">
            <h2>FIFO Pick Planner</h2>
            <span>Prevents newer stock from being chosen first</span>
          </div>
          <form onSubmit={handlePickSubmit} className="pick-form">
            <label htmlFor="skuCode">SKU Code</label>
            <input id="skuCode" value={skuCode} onChange={(event) => setSkuCode(event.target.value)} />
            <label htmlFor="qty">Quantity</label>
            <input
              id="qty"
              type="number"
              min={1}
              value={quantity}
              onChange={(event) => setQuantity(Number(event.target.value))}
            />
            <button type="submit">Suggest Pick Path</button>
          </form>

          {pickSuggestion && (
            <div className="pick-result">
              <p>
                Allocation: {pickSuggestion.allocatedQuantity} / {pickSuggestion.requestedQuantity}
              </p>
              {pickSuggestion.lines.map((line) => (
                <div className="pick-line" key={`${line.licensePlateNumber}-${line.binCode}`}>
                  <strong>{line.binCode}</strong>
                  <span>{line.licensePlateNumber}</span>
                  <span>{line.quantityToPick} units</span>
                  <span>Arrived {new Date(line.arrivalDate).toLocaleDateString()}</span>
                </div>
              ))}
            </div>
          )}
        </article>

        <article className="panel">
          <div className="panel-heading">
            <h2>QA Hold / Quarantine</h2>
            <span>Moves damaged inventory out of pick flow</span>
          </div>
          <form onSubmit={handleQuarantineSubmit} className="pick-form">
            <label htmlFor="quarantineLpn">License Plate Number</label>
            <input
              id="quarantineLpn"
              value={quarantineLpn}
              onChange={(event) => setQuarantineLpn(event.target.value)}
            />
            <button type="submit">Send To Quarantine</button>
          </form>
        </article>
      </section>

      <section className="ops-grid">
        <section className="panel">
          <div className="panel-heading">
            <h2>Inventory Ledger</h2>
            <span>Persistent stock view from SQLite</span>
          </div>
          <div className="inventory-table">
            <div className="table-header">
              <span>SKU</span>
              <span>Bin</span>
              <span>LPN</span>
              <span>Status</span>
              <span>Qty</span>
              <span>Arrival</span>
            </div>
            {inventory.map((item) => (
              <div className="table-row" key={item.licensePlateNumber}>
                <span>{item.skuCode}</span>
                <span>{item.binCode}</span>
                <span>{item.licensePlateNumber}</span>
                <span className={`status-tag ${item.status.toLowerCase()}`}>{item.status}</span>
                <span>{item.quantityOnHand}</span>
                <span>{new Date(item.arrivalDate).toLocaleDateString()}</span>
              </div>
            ))}
          </div>
        </section>

        <aside className="panel activity-panel">
          <div className="panel-heading">
            <h2>Recent Activity</h2>
            <span>{auditTrail.length} tracked events</span>
          </div>
          <div className="activity-list">
            {auditTrail.slice(0, 8).map((entry) => (
              <article key={entry.id} className="activity-item">
                <strong>{entry.action}</strong>
                <span>{entry.userId}</span>
                <p>{entry.details}</p>
                <time>{new Date(entry.occurredAt).toLocaleString()}</time>
              </article>
            ))}
          </div>
        </aside>
      </section>
    </main>
  );
}

function MetricCard({ label, value, accent }: { label: string; value: number; accent: "green" | "amber" | "red" | "blue" }) {
  return (
    <article className={`metric-card ${accent}`}>
      <span>{label}</span>
      <strong>{value}</strong>
    </article>
  );
}

function playFeedbackTone(isSuccess: boolean) {
  if (typeof window === "undefined" || !("AudioContext" in window)) {
    return;
  }

  const context = new window.AudioContext();
  const oscillator = context.createOscillator();
  const gain = context.createGain();

  oscillator.type = "sine";
  oscillator.frequency.value = isSuccess ? 880 : 240;
  gain.gain.value = 0.03;

  oscillator.connect(gain);
  gain.connect(context.destination);
  oscillator.start();
  oscillator.stop(context.currentTime + 0.09);
}
