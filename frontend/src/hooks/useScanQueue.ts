import { useEffect, useState } from "react";

const STORAGE_KEY = "cloud-wms-offline-scan-queue";

export interface OfflineScanEvent {
  id: string;
  type: "pick" | "receive" | "transfer";
  barcode: string;
  createdAt: string;
}

export function useScanQueue() {
  const [queue, setQueue] = useState<OfflineScanEvent[]>(() => {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as OfflineScanEvent[]) : [];
  });

  useEffect(() => {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(queue));
  }, [queue]);

  const enqueue = (event: Omit<OfflineScanEvent, "id" | "createdAt">) => {
    setQueue((current) => [
      ...current,
      {
        ...event,
        id: crypto.randomUUID(),
        createdAt: new Date().toISOString()
      }
    ]);
  };

  const clear = () => setQueue([]);

  return {
    queue,
    enqueue,
    clear
  };
}
