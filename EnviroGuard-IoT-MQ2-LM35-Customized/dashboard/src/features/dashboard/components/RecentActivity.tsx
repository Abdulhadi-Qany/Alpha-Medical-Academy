import { getHistory, useHistory } from "../../../stores/historyStore";
import type { HistorySeries } from "../../../stores/historyStore";
import type { HistoryPoint } from "../../../services/esp32/esp32Types";

interface ActivityRow {
  t: number;
  series: HistorySeries;
  value: number;
}

const labels: Record<HistorySeries, { name: string; unit: string; decimals: number }> = {
  gas: { name: "MQ-2 raw ADC", unit: "", decimals: 0 },
  temperature: { name: "Temperature", unit: "°C", decimals: 1 },
};

function mergeRecent(limit = 8): ActivityRow[] {
  const rows: ActivityRow[] = [];
  (Object.keys(labels) as HistorySeries[]).forEach((series) => {
    getHistory(series).forEach((point: HistoryPoint) => {
      rows.push({ t: point.t, series, value: point.value });
    });
  });
  rows.sort((a, b) => b.t - a.t || a.series.localeCompare(b.series));
  return rows.slice(0, limit);
}

export function RecentActivity() {
  // Subscribe to history changes so the list refreshes with new samples.
  useHistory("temperature");
  useHistory("gas");

  const rows = mergeRecent();

  if (rows.length === 0) {
    return (
      <p className="rounded-lg bg-surface-alt p-4 text-xs text-muted">
        No samples yet. Activity appears after the first fresh reading from the ESP32. Samples are temporary and reset when the page is reloaded.
      </p>
    );
  }

  return (
    <div className="overflow-x-auto">
      <table className="w-full text-left text-xs">
        <thead className="text-muted">
          <tr className="border-b border-line">
            <th className="py-2 pr-3 font-medium">Time</th>
            <th className="py-2 pr-3 font-medium">Reading</th>
            <th className="py-2 font-medium">Value</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => {
            const meta = labels[row.series];
            return (
              <tr key={`${row.series}-${row.t}`} className="border-b border-line last:border-0">
                <td className="whitespace-nowrap py-2 pr-3 tabular-nums text-muted">
                  {new Date(row.t).toLocaleTimeString()}
                </td>
                <td className="py-2 pr-3 text-ink">{meta.name}</td>
                <td className="py-2 font-medium tabular-nums text-ink">
                  {row.value.toFixed(meta.decimals)}
                  {meta.unit ? ` ${meta.unit}` : ""}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
      <p className="mt-2 text-[11px] text-subtle">
        Recent samples exist only during this dashboard session and reset when the page is reloaded.
      </p>
    </div>
  );
}
