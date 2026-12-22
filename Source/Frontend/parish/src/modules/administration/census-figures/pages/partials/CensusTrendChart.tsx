import { CartesianGrid, LabelList, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { PrimaryCard } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import type { CensusReport } from '../../types/CensusFigure.types'
import { trendRows } from '../../utils/censusFigureUtils'

export interface CensusTrendChartProps {
  report: CensusReport
}

const AXIS = { tick: { fill: 'var(--fg-muted)', fontSize: 12 }, axisLine: false, tickLine: false } as const
const TOOLTIP = { background: 'var(--surface-raised)', border: '1px solid var(--line)', borderRadius: 8, color: 'var(--fg)', fontSize: 12 } as const
const CHART_HEIGHT = 280

/** A chart value as text with thousands separators; a value that is not a number shows as 0. */
const numberText = (value: unknown): string => formatInteger(typeof value === 'number' ? value : 0)

/** "Year-Wise Census Trends": one line chart with two lines, the parishioners and the households of each census year up to the one reported, the parishioners labelled. */
export function CensusTrendChart({ report }: CensusTrendChartProps) {
  //#region Render
  return (
    <PrimaryCard id="cardCensusTrends" title="Year-Wise Census Trends" description="Registered parishioners and households in each census year">
      <ResponsiveContainer width="100%" height={CHART_HEIGHT}>
        <LineChart accessibilityLayer data={trendRows(report)} margin={{ left: 8, right: 16, top: 24 }}>
          <CartesianGrid vertical={false} stroke="var(--grid)" strokeDasharray="3 3" />
          <XAxis dataKey="name" {...AXIS} />
          <YAxis {...AXIS} tickFormatter={(value: number) => formatInteger(value)} />
          <Tooltip contentStyle={TOOLTIP} formatter={(value) => numberText(value)} />
          <Legend iconType="circle" />
          <Line type="monotone" dataKey="parishioners" name="Parishioners" stroke="var(--chart-1)" strokeWidth={3} dot={{ r: 4 }}>
            <LabelList dataKey="parishioners" position="top" fill="var(--chart-1)" fontSize={13} formatter={(value) => numberText(value)} />
          </Line>
          <Line type="monotone" dataKey="households" name="Households" stroke="var(--chart-2)" strokeWidth={3} dot={{ r: 4 }} />
        </LineChart>
      </ResponsiveContainer>
    </PrimaryCard>
  )
  //#endregion
}
