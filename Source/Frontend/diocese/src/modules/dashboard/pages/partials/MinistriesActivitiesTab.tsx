import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard, DonutChartCard } from '@app/components/charts'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Grid, Stack, Text } from '@app/components/layout'
import { Alert, Badge, PageSpinner, SecondaryCard, SegmentedControl } from '@app/components/ui'
import { formatAmount } from '@app/utilities/format'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useHealthMinistriesActivities } from '../../hooks/useHealthDashboard'
import type { HealthActivitiesBlock, HealthPeriod, MinistryRow } from '../../types/HealthDashboard.types'
import { toDatums } from '../../utils/healthDashboardUtils'
import { HealthMissing } from './HealthMissing'

type MinistryView = 'ministries' | 'activities' | 'attention' | 'finance'

const VIEWS = [
  { key: 'ministries', id: 'segMinistriesMinistries', label: 'Ministries' },
  { key: 'activities', id: 'segMinistriesActivities', label: 'Activities' },
  { key: 'attention', id: 'segMinistriesAttention', label: 'Overdue And Outcomes' },
  { key: 'finance', id: 'segMinistriesFinance', label: 'Approvals And Budget' },
] as const

const PAGE_SIZE = 5

export interface MinistriesActivitiesTabProps {
  period: HealthPeriod
  pageTitle: string
}

/**
 * Ministries & Activities: the ministries by organizational level and kind (a paged list), the activities by status (Planned, Pending, In Progress, Completed, Postponed, Cancelled) and planned against completed
 * by month, the overdue activities (derived, never mixed with Pending) with their recorded outcomes, and the approvals and expenditure. Approval status and budget are shown only when the API has them and the role may see
 * finance; otherwise the view says which source is missing.
 */
export function MinistriesActivitiesTab({ period, pageTitle }: MinistriesActivitiesTabProps) {
  //#region States
  const [view, setView] = useState<MinistryView>('ministries')
  const [rowsState, setRowsState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: PAGE_SIZE })
  //#endregion

  //#region Hooks
  const result = useHealthMinistriesActivities({ ...period, pageNumber: rowsState.pageIndex + 1, pageSize: rowsState.pageSize }, true)
  //#endregion

  //#region Columns
  const ministryColumns = useMemo<ColumnDef<MinistryRow>[]>(() => [
    { id: 'name', header: 'Ministry', accessorKey: 'name', enableSorting: false },
    { id: 'kind', header: 'Kind', accessorKey: 'kind', enableSorting: false },
    { id: 'level', header: 'Level', accessorKey: 'level', enableSorting: false },
    { id: 'established', header: 'Established', accessorFn: (row) => (row.establishedOn ? formatDate(row.establishedOn) : '-'), enableSorting: false },
    { id: 'members', header: 'Members', accessorKey: 'members', enableSorting: false },
    { id: 'status', header: 'Status', cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>, enableSorting: false },
  ], [])
  const overdueColumns = useMemo<ColumnDef<HealthActivitiesBlock['overdue'][number]>[]>(() => [
    { id: 'title', header: 'Overdue Activity', accessorKey: 'title' },
    { id: 'ministry', header: 'Ministry', accessorFn: (row) => row.ministryName ?? '-' },
    { id: 'startsAt', header: 'Planned For', accessorFn: (row) => formatDateTime(row.startsAt) },
  ], [])
  const outcomeColumns = useMemo<ColumnDef<HealthActivitiesBlock['outcomes'][number]>[]>(() => [
    { id: 'title', header: 'Activity', accessorKey: 'title' },
    { id: 'outcome', header: 'Outcome', accessorFn: (row) => row.resultsAchieved ?? '-' },
  ], [])
  //#endregion

  //#region Render
  const data = result.data
  return (
    <Stack gap={3}>
      <SegmentedControl id="segMinistriesView" label="Ministries View" items={[...VIEWS]} value={view} onChange={setView} />
      {result.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(result.error)}</Alert> : null}
      {result.isLoading ? <PageSpinner /> : null}
      {data && view === 'ministries' ? (
        <Grid cols="1-2" gap={3}>
          <DonutChartCard title="Ministries By Level" data={toDatums(data.ministries.byLevel)} totalLabel="Ministries" height={150} emptyTitle="No Ministries Yet" />
          <SecondaryCard title="Ministries">
            <DataTable id="tblHealthMinistries" level="secondary" embedded columns={ministryColumns} data={data.ministries.rows.items} getRowId={(row) => `${row.level}-${String(row.id)}`} searchable={false} hidePrint columnMenu={false} loading={result.isFetching} server={{ total: data.ministries.rows.totalCount, state: rowsState, onStateChange: setRowsState }} emptyTitle="No Ministries" />
          </SecondaryCard>
        </Grid>
      ) : null}
      {data && view === 'activities' ? (
        <Grid cols={3} gap={3}>
          <DonutChartCard title="Activities By Status" data={toDatums(data.activities.byStatus)} totalLabel="Activities" height={150} emptyTitle="No Activities In This Period" />
          <BarChartCard title="Planned By Month" data={data.activities.plannedVsCompleted.map((row) => ({ name: row.month, value: row.planned }))} height={150} emptyTitle="Nothing Planned" />
          <BarChartCard title="Completed By Month" data={data.activities.plannedVsCompleted.map((row) => ({ name: row.month, value: row.completed }))} height={150} emptyTitle="Nothing Completed" />
        </Grid>
      ) : null}
      {data && view === 'attention' ? (
        <Grid cols={2} gap={3}>
          <SecondaryCard title="Overdue Activities"><DataTable id="tblOverdueActivities" level="secondary" embedded columns={overdueColumns} data={data.activities.overdue} getRowId={(row) => String(row.id)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Overdue Activities" /></SecondaryCard>
          <SecondaryCard title="Recorded Outcomes"><DataTable id="tblActivityOutcomes" level="secondary" embedded columns={outcomeColumns} data={data.activities.outcomes} getRowId={(row) => String(row.id)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Outcomes Recorded" /></SecondaryCard>
        </Grid>
      ) : null}
      {data && view === 'finance' ? (
        <Grid cols={2} gap={3}>
          <SecondaryCard title="Approvals">
            {data.approval.available ? <Text>Approval records are available.</Text> : <HealthMissing source={data.approval.missingSource} />}
          </SecondaryCard>
          <SecondaryCard title="Expenditure">
            {data.budget.available && data.budget.expenses !== null
              ? <Text size="lg" weight="semibold">{formatAmount(data.budget.expenses)}</Text>
              : <HealthMissing title={data.canSeeFinance === false ? 'Not Shown For Your Role' : 'No Data Source Yet'} source={data.budget.missingSource ?? (data.canSeeFinance === false ? 'Finance figures are shown only to roles with a right on the finance data.' : null)} />}
          </SecondaryCard>
        </Grid>
      ) : null}
    </Stack>
  )
  //#endregion
}
