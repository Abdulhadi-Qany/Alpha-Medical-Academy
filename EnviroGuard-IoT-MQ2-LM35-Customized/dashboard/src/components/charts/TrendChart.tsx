import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import type { HistoryPoint } from "../../services/esp32/esp32Types";

interface TrendChartProps {
  title: string;
  data: HistoryPoint[];
  color: string;
  unit: string;
  decimals?: number;
  emptyText?: string;
}

export function TrendChart({ title, data, color, unit, decimals = 1, emptyText = "Waiting for live readings..." }: TrendChartProps) {
  return (
    <section className="rounded-xl border border-line bg-surface p-4">
      <header className="mb-2 flex items-center justify-between gap-2">
        <h2 className="text-sm font-semibold text-ink">{title}</h2>
        <span className="text-[11px] text-muted">{data.length} pts saved</span>
      </header>
      {data.length === 0 ? (
        <div className="grid h-48 place-items-center rounded-lg bg-surface-alt text-xs text-muted">
          {emptyText}
        </div>
      ) : (
        <div className="h-48 w-full">
          <ResponsiveContainer width="100%" height="100%">
            <LineChart data={data} margin={{ top: 6, right: 10, bottom: 0, left: -12 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="var(--eg-border)" />
              <XAxis
                dataKey="t"
                type="number"
                domain={["dataMin", "dataMax"]}
                tickFormatter={(value: number) =>
                  new Date(value).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit", second: "2-digit" })
                }
                tick={{ fontSize: 10, fill: "var(--eg-text-subtle)" }}
                stroke="var(--eg-border)"
                minTickGap={28}
              />
              <YAxis
                tick={{ fontSize: 10, fill: "var(--eg-text-subtle)" }}
                stroke="var(--eg-border)"
                width={48}
                tickFormatter={(value: number) => value.toFixed(0)}
              />
              <Tooltip
                labelFormatter={(value) => new Date(Number(value)).toLocaleTimeString()}
                formatter={(value) => [`${Number(value).toFixed(decimals)} ${unit}`, title]}
                contentStyle={{
                  background: "var(--eg-surface)",
                  border: "1px solid var(--eg-border)",
                  borderRadius: 8,
                  fontSize: 12,
                  color: "var(--eg-text)",
                }}
              />
              <Line
                type="monotone"
                dataKey="value"
                stroke={color}
                strokeWidth={2}
                dot={false}
                isAnimationActive={false}
              />
            </LineChart>
          </ResponsiveContainer>
        </div>
      )}
    </section>
  );
}
