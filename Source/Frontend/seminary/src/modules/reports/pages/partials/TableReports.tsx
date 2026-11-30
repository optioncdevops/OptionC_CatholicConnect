import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard } from '@app/components/charts'
import { DataTable } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useEvaluationsDue, useOrdinations, useStageBySponsor } from '../../hooks/useReports'
import type { EvaluationReportRow, OrdinationRow, ReportFilters, StageBySponsorRow } from '../../types/Reports.types'
import { CATEGORY_OPTIONS, CATEGORY_TONE } from '../../utils/reportsUtils'

/** a) Seminarians By Stage And Sponsor: a chart of the stages and a pivot table, one line per sponsor; Export writes Excel. */
export function StageBySponsorReport({ filters }: { filters: ReportFilters }) {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useStageBySponsor(filters, true)
  //#endregion

  //#region Columns
  const stages = data?.stages
  const columns = useMemo<ColumnDef<StageBySponsorRow>[]>(() => [
    { id: 'sponsor', header: 'Sponsor', accessorKey: 'sponsor' },
    ...(stages ?? []).map((stage): ColumnDef<StageBySponsorRow> => ({ id: stage, header: stage, accessorFn: (row) => row.counts[stage] ?? 0, meta: { align: 'center' } })),
    { id: 'total', header: 'Total', accessorKey: 'total', meta: { align: 'center' }, cell: ({ row }) => <Text weight="semibold">{intToText(row.original.total)}</Text> },
  ], [stages])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <BarChartCard title="Seminarians By Stage" description="Seminarians in formation (active or on leave) in each stage." data={data?.chart ?? []} emptyTitle="No Seminarians" />
      <DataTable
        id="tblStageBySponsor" columns={columns} data={data?.rows ?? []} getRowId={(row) => row.sponsor} loading={isLoading || isFetching} error={error ? errorMessage(error) : undefined}
        exportFileName="seminarians-by-stage-and-sponsor" searchable={false} emptyTitle="No Seminarians" emptyDescription="Nothing matches these filters."
      />
    </Stack>
  )
  //#endregion
}

/** b) Evaluations Due, Missing And Awaiting Acknowledgment, by cycle. */
export function EvaluationsDueReport({ filters }: { filters: ReportFilters }) {
  //#region Hooks
  const { data = [], isLoading, isFetching, error } = useEvaluationsDue(filters, true)
  //#endregion

  //#region States
  const [category, setCategory] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const rows = useMemo(() => data.filter((row) => !category || row.category === category), [data, category])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EvaluationReportRow>[]>(() => [
    { id: 'seminarian', header: 'Seminarian', accessorKey: 'seminarian' },
    { id: 'sponsor', header: 'Sponsor', accessorKey: 'sponsor' },
    { id: 'stage', header: 'Stage', accessorKey: 'stage' },
    { id: 'yearLevel', header: 'Year Level', accessorKey: 'yearLevel' },
    { id: 'formator', header: 'Formator', accessorKey: 'formator' },
    { id: 'cycle', header: 'Cycle', accessorKey: 'cycle' },
    { id: 'status', header: 'Status', accessorKey: 'status' },
    { id: 'category', header: 'Category', accessorKey: 'category', cell: ({ row }) => <Badge tone={CATEGORY_TONE[row.original.category]} dot>{row.original.category}</Badge> },
    { id: 'dueDate', header: 'Due Date', accessorFn: (row) => row.dueDate ?? '', cell: ({ row }) => formatDate(row.original.dueDate) || '-' },
    { id: 'releasedOn', header: 'Released On', accessorFn: (row) => row.releasedOn ?? '', cell: ({ row }) => formatDate(row.original.releasedOn) || '-' },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable
      id="tblEvaluationsDue" columns={columns} data={rows} getRowId={(row) => row.key} loading={isLoading || isFetching} error={error ? errorMessage(error) : undefined}
      exportFileName="evaluations-due"
      filters={<Row><Select id="filterEvaluationCategory" label="Category" placeholder="All categories" options={CATEGORY_OPTIONS} value={category} onChange={setCategory} searchable={false} /></Row>}
      emptyTitle="Nothing Due" emptyDescription="Every evaluation of these filters is acknowledged."
    />
  )
  //#endregion
}

/** f) Expected Ordinations By Year: diaconate and priesthood (received, planned on a petition, or expected after the diaconate), by year and sponsor. */
export function OrdinationsReport({ filters }: { filters: ReportFilters }) {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useOrdinations(filters, true)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<OrdinationRow>[]>(() => [
    { id: 'year', header: 'Year', accessorKey: 'year' },
    { id: 'milestone', header: 'Ordination', accessorKey: 'milestone', cell: ({ row }) => <Badge tone={row.original.milestone === 'Priesthood' ? 'gold' : 'primary'}>{row.original.milestone}</Badge> },
    { id: 'seminarian', header: 'Seminarian', accessorKey: 'seminarian' },
    { id: 'sponsor', header: 'Sponsor', accessorKey: 'sponsor' },
    { id: 'date', header: 'Date', accessorKey: 'date', cell: ({ row }) => formatDate(row.original.date) || '-' },
    { id: 'status', header: 'Status', accessorKey: 'status' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <BarChartCard title="Expected Ordinations By Year" description="Diaconate and priesthood ordinations in each year." data={data?.chart ?? []} emptyTitle="No Ordinations Expected" />
      <DataTable
        id="tblOrdinations" columns={columns} data={data?.rows ?? []} getRowId={(row) => row.key} loading={isLoading || isFetching} error={error ? errorMessage(error) : undefined}
        exportFileName="expected-ordinations" emptyTitle="No Ordinations" emptyDescription="Nothing matches these filters."
      />
    </Stack>
  )
  //#endregion
}
