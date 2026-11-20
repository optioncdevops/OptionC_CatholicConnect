import { Area, AreaChart, Bar, BarChart, CartesianGrid, Cell, LabelList, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { PrimaryCard } from '@app/components/ui/Card'

/** Chart colours come from the theme tokens, so a chart follows light / dark and a brand change. */
export const CHART_COLORS = ['var(--color-primary-600)', 'var(--color-gold-500)', 'var(--color-info-500)', 'var(--color-success-500)', 'var(--color-danger-500)', 'var(--color-primary-300)']

const axisProps = { tick: { fill: 'var(--fg-muted)', fontSize: 12 }, axisLine: false, tickLine: false } as const
const gridProps = { vertical: false, stroke: 'var(--grid)' } as const
const tooltipStyle = { background: 'var(--surface-raised)', border: '1px solid var(--line)', borderRadius: 8, color: 'var(--fg)', fontSize: 12 }

/** The chart's numbers as a table for a screen reader, so the data is not only in colour and shape. */
function ChartSummary({ title, data }: { title: string; data: Datum[] }) {
  return (
    <table className="sr-only">
      <caption>{title}</caption>
      <thead><tr><th scope="col">Name</th><th scope="col">Value</th></tr></thead>
      <tbody>{data.map((d) => <tr key={d.name}><th scope="row">{d.name}</th><td>{d.value}</td></tr>)}</tbody>
    </table>
  )
}

export interface Datum {
  name: string
  value: number
}

interface ChartCardProps {
  /** Donut only: the caption under the total in the centre. */
  totalLabel?: string
  title: string
  description?: string
  data: Datum[]
  height?: number
}

export function BarChartCard({ title, description, data, height = 260 }: ChartCardProps) {
  return (
    <PrimaryCard title={title} description={description}>
      <ChartSummary title={title} data={data} />
      <div role="group" aria-label={`${title} chart`} style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <BarChart accessibilityLayer data={data} margin={{ left: -16, right: 8, top: 20 }}>
            <CartesianGrid {...gridProps} />
            <XAxis dataKey="name" {...axisProps} />
            <YAxis {...axisProps} />
            <Tooltip contentStyle={tooltipStyle} cursor={{ fill: 'var(--surface-muted)' }} />
            <Bar dataKey="value" fill="var(--color-primary-400)" activeBar={{ fill: 'var(--color-primary-600)' }} radius={[6, 6, 0, 0]}>
              <LabelList dataKey="value" position="top" fill="var(--fg)" fontSize={12} fontWeight={600} />
            </Bar>
          </BarChart>
        </ResponsiveContainer>
      </div>
    </PrimaryCard>
  )
}

export function AreaChartCard({ title, description, data, height = 260 }: ChartCardProps) {
  return (
    <PrimaryCard title={title} description={description}>
      <ChartSummary title={title} data={data} />
      <div role="group" aria-label={`${title} chart`} style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <AreaChart accessibilityLayer data={data} margin={{ left: -16, right: 8, top: 8 }}>
            <defs>
              <linearGradient id="area-fill" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0%" stopColor="var(--color-primary-500)" stopOpacity={0.35} />
                <stop offset="100%" stopColor="var(--color-primary-500)" stopOpacity={0} />
              </linearGradient>
            </defs>
            <CartesianGrid {...gridProps} />
            <XAxis dataKey="name" {...axisProps} />
            <YAxis {...axisProps} />
            <Tooltip
              content={({ active, label, payload }) => {
                const value = payload?.[0]?.value
                if (!active || typeof value !== 'number') return null
                const index = data.findIndex((d) => d.name === label)
                const previous = index > 0 ? data[index - 1]?.value : undefined
                const change = previous ? ((value - previous) / previous) * 100 : undefined
                return (
                  <div style={tooltipStyle} className="px-3 py-2 shadow-pop">
                    <p className="font-semibold">{label}</p>
                    <p>{value.toLocaleString('en-US')}</p>
                    {change !== undefined && <p className={change >= 0 ? 'text-success-600' : 'text-danger-600'}>{change >= 0 ? '+' : ''}{change.toFixed(1)}% vs previous</p>}
                  </div>
                )
              }}
            />
            <Area type="monotone" dataKey="value" stroke="var(--color-primary-600)" strokeWidth={2} fill="url(#area-fill)" />
          </AreaChart>
        </ResponsiveContainer>
      </div>
    </PrimaryCard>
  )
}

export function DonutChartCard({ title, description, data, totalLabel, height = 220 }: ChartCardProps) {
  const total = data.reduce((sum, d) => sum + d.value, 0)
  return (
    <PrimaryCard title={title} description={description}>
      <div className="flex flex-col items-center gap-4 sm:flex-row">
        <ChartSummary title={title} data={data} />
        <div role="group" aria-label={`${title} chart`} className="relative w-full sm:w-1/2" style={{ height }}>
          <ResponsiveContainer width="100%" height="100%">
            <PieChart accessibilityLayer>
              <Pie data={data} dataKey="value" nameKey="name" innerRadius="60%" outerRadius="85%" paddingAngle={2} stroke="none">
                {data.map((d, i) => <Cell key={d.name} fill={CHART_COLORS[i % CHART_COLORS.length]} />)}
              </Pie>
              <Tooltip contentStyle={tooltipStyle} />
            </PieChart>
          </ResponsiveContainer>
          <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
            <span className="font-heading text-3xl font-bold text-fg">{total}</span>
            {totalLabel && <span className="text-sm text-fg-muted">{totalLabel}</span>}
          </div>
        </div>
        <ul className="w-full space-y-2 text-sm sm:w-1/2">
          {data.map((d, i) => (
            <li key={d.name} className="flex items-center justify-between gap-3">
              <span className="flex items-center gap-2 text-fg"><span className="size-2.5 rounded-full" style={{ background: CHART_COLORS[i % CHART_COLORS.length] }} />{d.name}</span>
              <span className="font-medium text-fg-muted">{d.value} ({total ? Math.round((d.value / total) * 100) : 0}%)</span>
            </li>
          ))}
        </ul>
      </div>
    </PrimaryCard>
  )
}
