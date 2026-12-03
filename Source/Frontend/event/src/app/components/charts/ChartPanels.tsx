import { useState, type ReactNode } from 'react'
import { Bar, BarChart, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { EmptyState } from '@app/components/ui/EmptyState'
import { Card } from '@app/components/workspace'
import { CHART_STATUS, SERIES_COLORS, axisProps, tooltipStyle, usePrefersReducedMotion } from './chartTheme'

/** One category of a chart: its name, its number and the text the number is shown with (`$86,400.00`, `212 of 260`). */
export interface ChartRow {
  name: string
  value: number
  display: string
}

/** One row of a progress chart: `percent` fills the bar (0 to 100, never more); `label` is the text at the end of the row; `state` colours the bar only where the colour means something. */
export interface ProgressRow {
  name: string
  percent: number
  label: string
  state?: 'normal' | 'attention' | 'muted'
}

const isChartRow = (value: unknown): value is ChartRow => typeof value === 'object' && value !== null && 'name' in value && 'display' in value

/** The height one row of a horizontal chart needs (bar and breathing room), and the room above and below the rows. */
/** The chart width assumed before the first measure, in pixels. */
const DEFAULT_WIDTH = 600
const ROW_HEIGHT = 40
const CHART_PADDING = 16

/** The chart's numbers as a table for a screen reader, so the data is not only in colour and shape. */
function ChartSummary({ title, rows }: { title: string; rows: readonly { name: string; text: string }[] }) {
  return (
    <div className="sr-only"><table>
      <caption>{title}</caption>
      <thead><tr><th scope="col">Name</th><th scope="col">Value</th></tr></thead>
      <tbody>{rows.map((row) => <tr key={row.name}><th scope="row">{row.name}</th><td>{row.text}</td></tr>)}</tbody>
    </table></div>
  )
}

/** Splits a long label into at most two lines of `limit` characters (a break at a space where there is one); only the end of the second line is cut with an ellipsis. */
function twoLines(full: string, limit: number): string[] {
  if (full.length <= limit) return [full]
  const space = full.lastIndexOf(' ', limit)
  const cut = space > 0 ? space : limit
  const first = full.slice(0, cut).trimEnd()
  const rest = full.slice(cut).trimStart()
  return [first, rest.length > limit ? `${rest.slice(0, limit - 1)}…` : rest]
}

/** A category label that wraps onto a second line when it is too long for the axis (only a name longer than two lines is cut with an ellipsis); the full text is always the tooltip of the label. */
function TruncatedTick({ x, y, payload, limit = 22 }: { x?: number; y?: number; payload?: { value: string }; limit?: number }) {
  const full = payload?.value ?? ''
  const lines = twoLines(full, limit)
  return (
    <text x={x} y={y} dy={lines.length > 1 ? -2 : 4} textAnchor="end" fill="var(--fg-muted)" fontSize={12}>
      {lines.map((line, index) => <tspan key={`${String(index)}-${line}`} x={x} dy={index === 0 ? undefined : 13}>{line}</tspan>)}
      <title>{full}</title>
    </text>
  )
}

export interface ChartPanelProps {
  id?: string
  title: string
  description?: string
  /** The right side of the card header: a link or a button. */
  actions?: ReactNode
  /** The numbers of the chart for a screen reader (the same rows the chart draws). */
  summary: readonly { name: string; text: string }[]
  /** When set, the card shows this quiet message instead of the chart (no data to draw). */
  empty?: { title: string; description?: string } | null
  children?: ReactNode
}

/** The card every chart sits in: the title, the description, the action, the chart or its empty message, and the screen-reader table of the numbers. */
export function ChartPanel({ id, title, description, actions, summary, empty, children }: ChartPanelProps) {
  return (
    <Card id={id} title={title} description={description} actions={actions}>
      {empty ? <EmptyState compact title={empty.title} description={empty.description} /> : <><ChartSummary title={title} rows={summary} />{children}</>}
    </Card>
  )
}

export interface DonutPanelProps {
  id?: string
  title: string
  description?: string
  /** The categories; they must be mutually exclusive, so the centre total and the percentages add up. */
  data: readonly { name: string; value: number }[]
  /** The caption under the total in the centre (`Events`). */
  centerLabel: string
}

/** A donut of mutually exclusive categories: the total in the centre and a legend with each category's name, count and percentage (the colour is never the only sign of the category). */
export function DonutPanel({ id, title, description, data, centerLabel }: DonutPanelProps) {
  const still = usePrefersReducedMotion()
  const total = data.reduce((sum, item) => sum + item.value, 0)
  const percent = (value: number) => (total === 0 ? 0 : Math.round((value / total) * 100))
  return (
    <ChartPanel id={id} title={title} description={description} summary={data.map((item) => ({ name: item.name, text: `${String(item.value)} (${String(percent(item.value))}%)` }))} empty={total === 0 ? { title: 'No Data Yet', description: 'The chart appears when there are events.' } : null}>
      <div className="flex flex-col items-center gap-4 sm:flex-row">
        <div role="group" aria-label={`${title} chart`} className="relative h-52 w-full sm:w-1/2">
          <ResponsiveContainer width="100%" height="100%">
            <PieChart accessibilityLayer>
              <Pie data={[...data]} dataKey="value" nameKey="name" innerRadius="62%" outerRadius="88%" paddingAngle={data.filter((item) => item.value > 0).length > 1 ? 2 : 0} stroke="none" isAnimationActive={!still}>
                {data.map((item, index) => <Cell key={item.name} fill={SERIES_COLORS[index % SERIES_COLORS.length]} />)}
              </Pie>
              <Tooltip contentStyle={tooltipStyle} />
            </PieChart>
          </ResponsiveContainer>
          <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
            <span className="text-3xl font-semibold tracking-tight text-fg tabular-nums">{total}</span>
            <span className="text-sm text-fg-muted">{centerLabel}</span>
          </div>
        </div>
        <ul className="w-full space-y-2.5 text-sm sm:w-1/2">
          {data.map((item, index) => (
            <li key={item.name} className="flex items-center justify-between gap-3">
              <span className="flex items-center gap-2 text-fg"><span className="size-2.5 shrink-0 rounded-full" style={{ background: SERIES_COLORS[index % SERIES_COLORS.length] }} aria-hidden />{item.name}</span>
              <span className="text-fg-muted tabular-nums"><span className="font-semibold text-fg">{item.value}</span> &middot; {percent(item.value)}%</span>
            </li>
          ))}
        </ul>
      </div>
    </ChartPanel>
  )
}

export interface BarsPanelProps {
  id?: string
  title: string
  description?: string
  /** The figure above the chart (the total), shown prominently. */
  headline?: ReactNode
  rows: readonly ChartRow[]
  /** Shown instead of the chart when every value is zero (`undefined`: a chart of zero values is still drawn, so a zero category keeps its name). */
  empty?: { title: string; description?: string }
}

/** A horizontal bar chart of a few categories with the value written beside each bar; a zero category keeps its row and its value. */
export function BarsPanel({ id, title, description, headline, rows, empty }: BarsPanelProps) {
  const still = usePrefersReducedMotion()
  return (
    <ChartPanel id={id} title={title} description={description} summary={rows.map((row) => ({ name: row.name, text: row.display }))} empty={empty && rows.every((row) => row.value === 0) ? empty : null}>
      {headline}
      <div role="group" aria-label={`${title} chart`} style={{ height: rows.length * ROW_HEIGHT + CHART_PADDING }}>
        <ResponsiveContainer width="100%" height="100%">
          <BarChart accessibilityLayer layout="vertical" data={[...rows]} margin={{ top: 4, right: 0, bottom: 4, left: 0 }}>
            <XAxis type="number" hide domain={[0, (max: number) => (max === 0 ? 1 : max)]} />
            <YAxis yAxisId="values" orientation="right" type="category" dataKey="display" width={96} axisLine={false} tickLine={false} interval={0} tick={{ fill: 'var(--fg)', fontSize: 12, fontWeight: 600, textAnchor: 'start' }} />
            <YAxis type="category" dataKey="name" width={104} {...axisProps} />
            <Tooltip cursor={{ fill: 'var(--surface-muted)' }} content={({ active, payload }) => {
              const row = payload?.[0]?.payload as unknown
              return active && isChartRow(row) ? <div style={tooltipStyle} className="px-3 py-2 shadow-pop"><p className="font-semibold">{row.name}</p><p>{row.display}</p></div> : null
            }} />
            <Bar dataKey="value" radius={[0, 6, 6, 0]} barSize={18} isAnimationActive={!still} background={{ fill: 'var(--surface-muted)', radius: 6 }}>
              {rows.map((row, index) => <Cell key={row.name} fill={SERIES_COLORS[index % SERIES_COLORS.length]} />)}
            </Bar>
          </BarChart>
        </ResponsiveContainer>
      </div>
    </ChartPanel>
  )
}

export interface ProgressPanelProps {
  id?: string
  title: string
  description?: string
  actions?: ReactNode
  rows: readonly ProgressRow[]
  /** The room at the end of each row for its label, in pixels (the default fits a short label such as `4 of 9 · 44%`). */
  labelWidth?: number
  empty: { title: string; description?: string }
}

/** Horizontal progress bars, one row per item: the name at the start, the bar, and the text of the progress at the end. A row with `state` `muted` has no bar fill (no data to measure). */
export function ProgressPanel({ id, title, description, actions, rows, empty, labelWidth = 128 }: ProgressPanelProps) {
  const still = usePrefersReducedMotion()
  const [width, setWidth] = useState(DEFAULT_WIDTH)
  // On a narrow card the name and the label columns shrink with it, so the bar keeps room (a label wraps to a second line).
  const nameAxis = Math.min(150, Math.round(width * 0.3))
  const labelAxis = Math.min(labelWidth, Math.round(width * 0.38))
  const fill = (row: ProgressRow) => (row.state === 'attention' ? CHART_STATUS.attention : 'var(--chart-primary)')
  return (
    <ChartPanel id={id} title={title} description={description} actions={actions} summary={rows.map((row) => ({ name: row.name, text: row.label }))} empty={rows.length === 0 ? empty : null}>
      <div role="group" aria-label={`${title} chart`} style={{ height: rows.length * ROW_HEIGHT + CHART_PADDING }}>
        <ResponsiveContainer width="100%" height="100%" onResize={(next) => { setWidth(next) }}>
          <BarChart accessibilityLayer layout="vertical" data={rows.map((row) => ({ ...row, percent: row.state === 'muted' ? 0 : row.percent }))} margin={{ top: 4, right: 0, bottom: 4, left: 0 }}>
            <XAxis type="number" hide domain={[0, 100]} />
            <YAxis type="category" dataKey="name" width={nameAxis} tick={<TruncatedTick limit={Math.max(6, Math.floor(nameAxis / 7))} />} axisLine={false} tickLine={false} interval={0} />
            <YAxis yAxisId="labels" orientation="right" type="category" dataKey="label" width={labelAxis} axisLine={false} tickLine={false} interval={0} tick={{ fill: 'var(--fg-muted)', fontSize: 12, textAnchor: 'start' }} />
            <Bar dataKey="percent" radius={[0, 6, 6, 0]} barSize={14} isAnimationActive={!still} background={{ fill: 'var(--surface-muted)', radius: 6 }}>
              {rows.map((row, index) => <Cell key={`${row.name}-${String(index)}`} fill={fill(row)} />)}
            </Bar>
          </BarChart>
        </ResponsiveContainer>
      </div>
    </ChartPanel>
  )
}
