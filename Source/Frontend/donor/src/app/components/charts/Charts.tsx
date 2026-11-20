import { useSyncExternalStore } from 'react'
import { Area, AreaChart, Bar, BarChart, CartesianGrid, Cell, LabelList, Legend, Line, LineChart, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { PrimaryCard } from '@app/components/ui/Card'
import { EmptyState } from '@app/components/ui/EmptyState'

/** Chart colours come from the `--chart-N` theme tokens, so a chart follows light / dark and a brand change; each one is at least 3:1 on the card surface in both themes. */
export const CHART_COLORS = ['var(--chart-1)', 'var(--chart-2)', 'var(--chart-3)', 'var(--chart-4)', 'var(--chart-5)', 'var(--chart-6)']

const REDUCED_MOTION = '(prefers-reduced-motion: reduce)'
const subscribeMotion = (notify: () => void) => {
  const query = window.matchMedia(REDUCED_MOTION)
  query.addEventListener('change', notify)
  return () => { query.removeEventListener('change', notify) }
}
/** True when the person asked the system for less motion: the charts then draw at once instead of animating in. */
const usePrefersReducedMotion = () => useSyncExternalStore(subscribeMotion, () => window.matchMedia(REDUCED_MOTION).matches, () => false)

const axisProps = { tick: { fill: 'var(--fg-muted)', fontSize: 12 }, axisLine: false, tickLine: false } as const
const gridProps = { vertical: false, stroke: 'var(--grid)', strokeDasharray: '3 3' } as const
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

/** A category label split over two lines at a space, so every category stays visible (a zero value still has its name) instead of overlapping labels being dropped. */
function WrappedTick({ x, y, payload }: { x?: number; y?: number; payload?: { value: string } }) {
  const words = (payload?.value ?? '').split(' ')
  const half = Math.ceil(words.length / 2)
  const lines = words.length > 1 ? [words.slice(0, half).join(' '), words.slice(half).join(' ')] : words
  return (
    <g transform={`translate(${String(x ?? 0)},${String(y ?? 0)})`}>
      <text textAnchor="middle" fill="var(--fg-muted)" fontSize={12}>
        {lines.map((line) => <tspan key={line} x={0} dy={14}>{line}</tspan>)}
      </text>
    </g>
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
  /** Shown instead of the chart when every value is zero (or there is no value). */
  emptyTitle?: string
  emptyDescription?: string
  /** Donut only: how a value is written in the centre total, the legend and the tooltip (a money amount); the plain number without it. */
  formatValue?: (value: number) => string
}

/** True when there is nothing to draw: no value, or every value is zero. */
const hasNoData = (data: Datum[]) => data.every((d) => d.value === 0)

/** The card body of a chart with no data: a short, quiet message rather than an empty plot of zero-height bars. */
function NoChartData({ title, description }: { title?: string; description?: string }) {
  return <EmptyState compact title={title ?? 'No Data Yet'} description={description} />
}

export function BarChartCard({ title, description, data, height = 260, emptyTitle, emptyDescription }: ChartCardProps) {
  const still = usePrefersReducedMotion()
  if (hasNoData(data)) return <PrimaryCard title={title} description={description}><NoChartData title={emptyTitle} description={emptyDescription} /></PrimaryCard>
  return (
    <PrimaryCard title={title} description={description}>
      <ChartSummary title={title} data={data} />
      <div role="group" aria-label={`${title} chart`} style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <BarChart accessibilityLayer data={data} margin={{ left: -16, right: 8, top: 20 }}>
            <CartesianGrid {...gridProps} />
            <XAxis dataKey="name" {...axisProps} interval={0} height={44} tick={<WrappedTick />} />
            <YAxis {...axisProps} />
            <Tooltip contentStyle={tooltipStyle} cursor={{ fill: 'var(--surface-muted)' }} />
            <Bar dataKey="value" fill="var(--chart-1)" activeBar={{ fill: 'var(--chart-active)' }} radius={[6, 6, 0, 0]} maxBarSize={56} isAnimationActive={!still}>
              <LabelList dataKey="value" position="top" fill="var(--fg)" fontSize={12} fontWeight={600} />
            </Bar>
          </BarChart>
        </ResponsiveContainer>
      </div>
    </PrimaryCard>
  )
}

export function AreaChartCard({ title, description, data, height = 260 }: ChartCardProps) {
  const still = usePrefersReducedMotion()
  return (
    <PrimaryCard title={title} description={description}>
      <ChartSummary title={title} data={data} />
      <div role="group" aria-label={`${title} chart`} style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <AreaChart accessibilityLayer data={data} margin={{ left: -16, right: 8, top: 8 }}>
            <defs>
              <linearGradient id="area-fill" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0%" stopColor="var(--chart-1)" stopOpacity={0.35} />
                <stop offset="100%" stopColor="var(--chart-1)" stopOpacity={0} />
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
                    {change !== undefined && <p className={change >= 0 ? 'text-success-700 dark:text-success-400' : 'text-danger-700 dark:text-danger-400'}>{change >= 0 ? '+' : ''}{change.toFixed(1)}% vs previous</p>}
                  </div>
                )
              }}
            />
            <Area type="monotone" dataKey="value" stroke="var(--chart-1)" strokeWidth={2} fill="url(#area-fill)" isAnimationActive={!still} />
          </AreaChart>
        </ResponsiveContainer>
      </div>
    </PrimaryCard>
  )
}

export function DonutChartCard({ title, description, data, totalLabel, height = 220, emptyTitle, emptyDescription, formatValue }: ChartCardProps) {
  const still = usePrefersReducedMotion()
  const total = data.reduce((sum, d) => sum + d.value, 0)
  const show = (value: number) => (formatValue ? formatValue(value) : String(value))
  if (hasNoData(data)) return <PrimaryCard title={title} description={description}><NoChartData title={emptyTitle} description={emptyDescription} /></PrimaryCard>
  return (
    <PrimaryCard title={title} description={description}>
      <div className="flex flex-col items-center gap-4 sm:flex-row">
        <ChartSummary title={title} data={data} />
        <div role="group" aria-label={`${title} chart`} className="relative w-full sm:w-1/2" style={{ height }}>
          <ResponsiveContainer width="100%" height="100%">
            <PieChart accessibilityLayer>
              <Pie data={data} dataKey="value" nameKey="name" innerRadius="60%" outerRadius="85%" paddingAngle={2} stroke="none" isAnimationActive={!still}>
                {data.map((d, i) => <Cell key={d.name} fill={CHART_COLORS[i % CHART_COLORS.length]} />)}
              </Pie>
              <Tooltip contentStyle={tooltipStyle} formatter={(value) => (typeof value === 'number' ? show(value) : String(value))} />
            </PieChart>
          </ResponsiveContainer>
          <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
            <span className="font-heading text-3xl font-bold text-fg">{show(total)}</span>
            {totalLabel && <span className="text-sm text-fg-muted">{totalLabel}</span>}
          </div>
        </div>
        <ul className="w-full space-y-2 text-sm sm:w-1/2">
          {data.map((d, i) => (
            <li key={d.name} className="flex items-center justify-between gap-3">
              <span className="flex items-center gap-2 text-fg"><span className="size-2.5 rounded-full" style={{ background: CHART_COLORS[i % CHART_COLORS.length] }} />{d.name}</span>
              <span className="font-medium text-fg-muted">{show(d.value)} ({total ? Math.round((d.value / total) * 100) : 0}%)</span>
            </li>
          ))}
        </ul>
      </div>
    </PrimaryCard>
  )
}

/** One line of a `LineChartCard`: a stable key, the name in the legend and one value per category. */
export interface LineSeries {
  key: string
  name: string
  values: number[]
}

interface LineChartCardProps {
  title: string
  description?: string
  /** The labels of the x axis, in order (the months). */
  categories: string[]
  /** The lines; each has one value per category. */
  series: LineSeries[]
  height?: number
  /** Shown instead of the chart when there is no line or every value is zero. */
  emptyTitle?: string
  emptyDescription?: string
  /** How a value is written on the axis and in the tooltip (a money amount); the plain number without it. */
  formatValue?: (value: number) => string
}

/** A chart of several lines over the same categories (one line per series, colours from the chart tokens, a legend under it). */
export function LineChartCard({ title, description, categories, series, height = 300, emptyTitle, emptyDescription, formatValue }: LineChartCardProps) {
  const still = usePrefersReducedMotion()
  const show = (value: number) => (formatValue ? formatValue(value) : String(value))
  const empty = series.length === 0 || series.every((line) => line.values.every((value) => value === 0))
  if (empty) return <PrimaryCard title={title} description={description}><NoChartData title={emptyTitle} description={emptyDescription} /></PrimaryCard>
  const rows = categories.map((name, index) => ({ name, ...Object.fromEntries(series.map((line) => [line.key, line.values[index] ?? 0])) }))
  return (
    <PrimaryCard title={title} description={description}>
      <table className="sr-only">
        <caption>{title}</caption>
        <thead><tr><th scope="col">Name</th>{categories.map((name) => <th key={name} scope="col">{name}</th>)}</tr></thead>
        <tbody>{series.map((line) => <tr key={line.key}><th scope="row">{line.name}</th>{categories.map((name, index) => <td key={name}>{show(line.values[index] ?? 0)}</td>)}</tr>)}</tbody>
      </table>
      <div role="group" aria-label={`${title} chart`} style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <LineChart accessibilityLayer data={rows} margin={{ left: 8, right: 16, top: 8 }}>
            <CartesianGrid {...gridProps} />
            <XAxis dataKey="name" {...axisProps} />
            <YAxis {...axisProps} width={80} tickFormatter={(value: number) => show(value)} />
            <Tooltip contentStyle={tooltipStyle} formatter={(value) => (typeof value === 'number' ? show(value) : String(value))} />
            <Legend wrapperStyle={{ fontSize: 12 }} />
            {series.map((line, index) => (
              <Line key={line.key} type="monotone" dataKey={line.key} name={line.name} stroke={CHART_COLORS[index % CHART_COLORS.length]} strokeWidth={2} dot={{ r: 3 }} isAnimationActive={!still} />
            ))}
          </LineChart>
        </ResponsiveContainer>
      </div>
    </PrimaryCard>
  )
}
