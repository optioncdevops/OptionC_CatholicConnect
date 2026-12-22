import { AreaChartCard, BarChartCard } from '@app/components/charts'
import { Grid, Show, Stack, StatCard, MetricBar } from '@app/components/layout'
import { ReportTableCard } from '../../components/ReportTableCard'
import type { ReportResult, ReportRow, ReportTable } from '../../types/SchoolReport.types'

export interface ReportResultViewProps {
  result: ReportResult | undefined
  /** The report's tables of the previous run while a new run loads (`DataTable` shows its loader). */
  loading: boolean
  /** The tables a report has before its first answer (their known columns, no rows). */
  emptyTables: ReportTable[]
  exportFileName: string
  onOpenLink: (table: ReportTable, row: ReportRow) => void
}

/** The answer of a report run: its figures, its charts, then its tables. */
export function ReportResultView({ result, loading, emptyTables, exportFileName, onOpenLink }: ReportResultViewProps) {
  //#region Render
  const tables = result?.tables ?? emptyTables
  return (
    <Stack gap={6}>
      <Show when={(result?.stats.length ?? 0) > 0}>
        <MetricBar>
          {(result?.stats ?? []).map((stat) => <StatCard key={stat.id} label={stat.label} value={stat.value} />)}
        </MetricBar>
      </Show>
      <Show when={(result?.charts.length ?? 0) > 0}>
        <Grid cols={2}>
          {(result?.charts ?? []).map((chart) => (chart.kind === 'area'
            ? <AreaChartCard key={chart.id} title={chart.title} data={chart.data} />
            : <BarChartCard key={chart.id} title={chart.title} data={chart.data} />))}
        </Grid>
      </Show>
      {tables.map((table) => (
        <ReportTableCard
          key={table.id}
          id={table.id}
          title={table.title}
          columns={table.columns}
          rows={table.rows}
          loading={loading}
          exportFileName={tables.length > 1 ? `${exportFileName}-${table.id}` : exportFileName}
          nested
          link={table.link}
          onOpenLink={table.link ? (row) => { onOpenLink(table, row) } : undefined}
        />
      ))}
    </Stack>
  )
  //#endregion
}
