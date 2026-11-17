import { Area, AreaChart, Bar, BarChart, CartesianGrid, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { PrimaryCard } from '@app/components/ui/Card'

/** Chart colours come from the theme tokens, so a chart follows light / dark and a brand change. */
export const CHART_COLORS = ['var(--color-primary-600)', 'var(--color-gold-500)', 'var(--color-info-500)', 'var(--color-success-500)', 'var(--color-danger-500)', 'var(--color-primary-300)']

const axisProps = { tick: { fill: 'var(--fg-muted)', fontSize: 12 }, axisLine: false, tickLine: false } as const
const tooltipStyle = { background: 'var(--surface-raised)', border: '1px solid var(--line)', borderRadius: 8, color: 'var(--fg)', fontSize: 12 }

export interface Datum {
  name: string
  value: number
}

interface ChartCardProps {
  title: string
  description?: string
  data: Datum[]
  height?: number
}

export function BarChartCard({ title, description, data, height = 260 }: ChartCardProps) {
  return (
    <PrimaryCard title={title} description={description}>
      <div role="img" aria-label={`${title} bar chart`} style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <BarChart data={data} margin={{ left: -16, right: 8, top: 8 }}>
            <CartesianGrid vertical={false} stroke="var(--line)" />
            <XAxis dataKey="name" {...axisProps} />
            <YAxis {...axisProps} />
            <Tooltip contentStyle={tooltipStyle} cursor={{ fill: 'var(--surface-muted)' }} />
            <Bar dataKey="value" fill="var(--color-primary-600)" radius={[6, 6, 0, 0]} />
          </BarChart>
        </ResponsiveContainer>
      </div>
    </PrimaryCard>
  )
}

export function AreaChartCard({ title, description, data, height = 260 }: ChartCardProps) {
  return (
    <PrimaryCard title={title} description={description}>
      <div role="img" aria-label={`${title} area chart`} style={{ height }}>
        <ResponsiveContainer width="100%" height="100%">
          <AreaChart data={data} margin={{ left: -16, right: 8, top: 8 }}>
            <defs>
              <linearGradient id="area-fill" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0%" stopColor="var(--color-primary-500)" stopOpacity={0.35} />
                <stop offset="100%" stopColor="var(--color-primary-500)" stopOpacity={0} />
              </linearGradient>
            </defs>
            <CartesianGrid vertical={false} stroke="var(--line)" />
            <XAxis dataKey="name" {...axisProps} />
            <YAxis {...axisProps} />
            <Tooltip contentStyle={tooltipStyle} />
            <Area type="monotone" dataKey="value" stroke="var(--color-primary-600)" strokeWidth={2} fill="url(#area-fill)" />
          </AreaChart>
        </ResponsiveContainer>
      </div>
    </PrimaryCard>
  )
}

export function DonutChartCard({ title, description, data, height = 260 }: ChartCardProps) {
  const total = data.reduce((sum, d) => sum + d.value, 0)
  return (
    <PrimaryCard title={title} description={description}>
      <div className="flex flex-col items-center gap-4 sm:flex-row">
        <div role="img" aria-label={`${title} donut chart`} className="w-full sm:w-1/2" style={{ height }}>
          <ResponsiveContainer width="100%" height="100%">
            <PieChart>
              <Pie data={data} dataKey="value" nameKey="name" innerRadius="60%" outerRadius="85%" paddingAngle={2} stroke="none">
                {data.map((d, i) => <Cell key={d.name} fill={CHART_COLORS[i % CHART_COLORS.length]} />)}
              </Pie>
              <Tooltip contentStyle={tooltipStyle} />
            </PieChart>
          </ResponsiveContainer>
        </div>
        <ul className="w-full space-y-2 text-sm sm:w-1/2">
          {data.map((d, i) => (
            <li key={d.name} className="flex items-center justify-between gap-3">
              <span className="flex items-center gap-2 text-fg"><span className="size-2.5 rounded-full" style={{ background: CHART_COLORS[i % CHART_COLORS.length] }} />{d.name}</span>
              <span className="text-fg-muted">{d.value} ({total ? Math.round((d.value / total) * 100) : 0}%)</span>
            </li>
          ))}
        </ul>
      </div>
    </PrimaryCard>
  )
}
