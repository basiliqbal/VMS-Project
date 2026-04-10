import { FormEvent, useEffect, useRef, useState } from "react";
import { api } from "./api";
import { useScanQueue } from "./hooks/useScanQueue";
import type { DashboardSummary, InventoryLot, PickSuggestion } from "./types";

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
  const [pickSuggestion, setPickSuggestion] = useState<PickSuggestion | null>(null);
  const [skuCode, setSkuCode] = useState("SKU-1001");
  const [quantity, setQuantity] = useState(12);
  const [scanValue, setScanValue] = useState("");
  const [feedback, setFeedback] = useState<string>("Ready for scan");
  const [loading, setLoading] = useState(true);
  const scanInputRef = useRef<HTMLInputElement>(null);
  const { queue, enqueue, clear } = useScanQueue();

  useEffect(() => {
    const load = async () => {
      try {
        const [dashboardResponse, inventoryResponse] = await Promise.all([
          api.getDashboard(),
          api.getInventory()
        ]);

        setDashboard(dashboardResponse);
        setInventory(inventoryResponse);
      } catch (error) {
        setFeedback(error instanceof Error ? error.message : "Unable to load API");
      } finally {
        setLoading(false);
      }
    };

    void load();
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

  return (
    <main className="app-shell">
      <section className="hero-card">
        <div>
          <p className="eyebrow">Cloud WMS Starter</p>
          <h1>Mobile-first warehouse control with FIFO enforcement.</h1>
          <p className="hero-copy">
            This starter covers the first operational slice from your FRD: inventory visibility,
            receiving, damage segregation, and oldest-stock-first picking.
          </p>
        </div>
        <div className="status-panel">
          <span className="status-pill">{loading ? "Loading API..." : feedback}</span>
          <p>Zebra DataWedge mode can write scan results into the active scan field via intent handlers in a device wrapper.</p>
          <p>Legacy scanner mode is supported by keeping keyboard focus pinned to the scan input after each transaction.</p>
        </div>
      </section>

      <section className="stats-grid">
        <MetricCard label="Active Lots" value={dashboard.activeLots} accent="green" />
        <MetricCard label="Damaged Lots" value={dashboard.damagedLots} accent="amber" />
        <MetricCard label="Quarantine Lots" value={dashboard.quarantinedLots} accent="red" />
        <MetricCard label="Available Units" value={dashboard.availableUnits} accent="blue" />
      </section>

      <section className="content-grid">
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
      </section>

      <section className="panel">
        <div className="panel-heading">
          <h2>Oldest Active Inventory</h2>
          <span>Starter desktop view for supervisors</span>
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
              <span>{item.status}</span>
              <span>{item.quantityOnHand}</span>
              <span>{new Date(item.arrivalDate).toLocaleDateString()}</span>
            </div>
          ))}
        </div>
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
