import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AreaChartCard, BarChartCard } from '@app/components/charts'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Grid, Stack, Text } from '@app/components/layout'
import { Alert, PageSpinner, SecondaryCard, SegmentedControl } from '@app/components/ui'
import { KpiCard, type KpiTone } from '@app/components/workspace'
import { useHealthParishAnalytics, useHealthParishDirectory } from '../../hooks/useHealthDashboard'
import type { HealthCompareMode, HealthParishRow, HealthPeriod, ParishCompletenessRow, ParishDataQualityRow, ParishLifecycleBlock, ParishWithoutPastor, ParishYearRow } from '../../types/HealthDashboard.types'
import { formatDate } from '@app/utilities/dateFormat'
import { formatCount } from '../../utils/dashboardUtils'
import { toDatums } from '../../utils/healthDashboardUtils'
import { HealthMissing } from './HealthMissing'
import { ParishDrilldownModal } from './ParishDrilldownModal'

type ParishView = 'lifecycle' | 'years' | 'deaneries' | 'attention' | 'directory'

const VIEWS = [
  { key: 'lifecycle', id: 'segParishLifecycle', label: 'Opening To Closing' },
  { key: 'years', id: 'segParishYears', label: 'Growth By Year' },
  { key: 'deaneries', id: 'segParishDeaneries', label: 'By Deanery' },
  { key: 'attention', id: 'segParishAttention', label: 'Needs Attention' },
  { key: 'directory', id: 'segParishDirectory', label: 'Parish Directory' },
] as const

const PAGE_SIZE = 5

interface LifecycleLine {
  key: keyof ParishLifecycleBlock
  label: string
  tone: KpiTone
  /** The sign shown before the figure in the roll-forward: Opening + Established + Reopened - Closed - Suppressed - Merged Away = Closing. */
  sign: '' | '+' | '-' | '='
}

const LIFECYCLE: readonly LifecycleLine[] = [
  { key: 'opening', label: 'Opening Count', tone: 'primary', sign: '' },
  { key: 'established', label: 'Newly Established', tone: 'success', sign: '+' },
  { key: 'reopened', label: 'Reopened', tone: 'success', sign: '+' },
  { key: 'closed', label: 'Closed', tone: 'warning', sign: '-' },
  { key: 'suppressed', label: 'Suppressed', tone: 'warning', sign: '-' },
  { key: 'mergedAway', label: 'Merged Into Another Parish', tone: 'info', sign: '-' },
  { key: 'closing', label: 'Closing Count', tone: 'primary', sign: '=' },
  { key: 'missionParishes', label: 'Mission Parishes (Not Counted)', tone: 'secondary', sign: '' },
]

export interface ParishAnalyticsTabProps {
  period: HealthPeriod
  compareMode: HealthCompareMode
  pageTitle: string
  /** The role may record parish events (the right on the Parish page); the API checks it again. */
}

/**
 * Parish Analytics: the roll-forward from the opening to the closing count of the selected period (new, reopened, closed, suppressed and merged parishes; a merger removes the merged-away parish and never
 * adds a second one), the closing count of each of the last ten years, the distribution by deanery, and the parishes that need attention (no pastor, missing profile fields, deleted with no recorded date).
 * A parish row opens its drill-down. Record Parish Event adds a history row; nothing before the first recorded event is guessed.
 */
export function ParishAnalyticsTab({ period, compareMode, pageTitle }: ParishAnalyticsTabProps) {
  //#region States
  const [view, setView] = useState<ParishView>('lifecycle')
  const [directoryState, setDirectoryState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: PAGE_SIZE })
  const [drill, setDrill] = useState<{ id: number; name: string }>()
  //#endregion

  //#region Hooks
  const analytics = useHealthParishAnalytics(period, true)
  const sort = directoryState.sorting[0]
  const directory = useHealthParishDirectory({ pageNumber: directoryState.pageIndex + 1, pageSize: directoryState.pageSize, search: directoryState.search, sortBy: sort?.id, sortDescending: sort?.desc }, view === 'directory')
  //#endregion

  //#region Columns
  const yearColumns = useMemo<ColumnDef<ParishYearRow>[]>(() => [
    { id: 'year', header: 'Year', accessorKey: 'year' },
    { id: 'closing', header: 'Parishes At Year End', accessorKey: 'closingCount' },
    { id: 'established', header: 'Established', accessorKey: 'established' },
    { id: 'closed', header: 'Closed Or Merged', accessorKey: 'closed' },
  ], [])
  const directoryColumns = useMemo<ColumnDef<HealthParishRow>[]>(() => [
    { id: 'name', header: 'Parish', accessorKey: 'name' },
    { id: 'code', header: 'Parish Id', accessorKey: 'code' },
    { id: 'vicariateName', header: 'Deanery', accessorFn: (row) => row.vicariateName ?? '-' },
    { id: 'establishedOn', header: 'Established', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'pastorName', header: 'Pastor', accessorFn: (row) => row.pastorName ?? '-' },
  ], [])
  const pastorColumns = useMemo<ColumnDef<ParishWithoutPastor>[]>(() => [
    { id: 'parish', header: 'Parish', accessorKey: 'parishName' },
    { id: 'deanery', header: 'Deanery', accessorFn: (row) => row.vicariateName ?? '-' },
  ], [])
  const completenessColumns = useMemo<ColumnDef<ParishCompletenessRow>[]>(() => [
    { id: 'field', header: 'Profile Field', accessorKey: 'field' },
    { id: 'missing', header: 'Parishes Missing It', accessorKey: 'missingCount' },
  ], [])
  const qualityColumns = useMemo<ColumnDef<ParishDataQualityRow>[]>(() => [
    { id: 'parish', header: 'Parish', accessorKey: 'parishName' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? 'Deleted with no recorded date' },
  ], [])
  //#endregion

  //#region Render
  const data = analytics.data
  const compare = data?.comparisonLifecycle
  return (
    <Stack gap={3}>
      <SegmentedControl id="segParishView" label="Parish View" items={[...VIEWS]} value={view} onChange={setView} />
      {analytics.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(analytics.error)}</Alert> : null}
      {analytics.isLoading ? <PageSpinner /> : null}
      {data && view === 'lifecycle' ? (
        <Grid cols={4} gap={3}>
          {LIFECYCLE.map((line) => {
            const previous = compare ? compare[line.key] : undefined
            const note = compareMode !== 0 && previous !== undefined ? `Comparison period: ${formatCount(previous)}` : undefined
            return <KpiCard key={line.key} id={`crdParish${line.key.charAt(0).toUpperCase()}${line.key.slice(1)}`} label={`${line.sign} ${line.label}`.trim()} value={formatCount(data.lifecycle[line.key])} zero={data.lifecycle[line.key] === 0} icon={<Text as="span" size="sm" weight="bold">{line.sign || '#'}</Text>} tone={line.tone} actions={note ? <Text size="xs" tone="muted">{note}</Text> : undefined} />
          })}
        </Grid>
      ) : null}
      {data && view === 'years' ? (
        <Grid cols={2} gap={3}>
          {data.byYear.length === 0 ? <SecondaryCard title="Parishes By Year"><HealthMissing source="No parish has an establishment date yet." /></SecondaryCard> : <AreaChartCard title="Parishes By Year" data={data.byYear.map((row) => ({ name: String(row.year), value: row.closingCount }))} height={170} />}
          <SecondaryCard title="Yearly Figures"><DataTable id="tblParishYears" level="secondary" embedded columns={yearColumns} data={data.byYear} getRowId={(row) => String(row.year)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Years" /></SecondaryCard>
        </Grid>
      ) : null}
      {data && view === 'deaneries' ? <BarChartCard title="Parishes By Deanery" data={toDatums(data.byVicariate)} height={210} emptyTitle="No Parishes Yet" /> : null}
      {data && view === 'attention' ? (
        <Grid cols={3} gap={3}>
          <SecondaryCard title="Parishes Without A Pastor"><DataTable id="tblParishesWithoutPastor" level="secondary" embedded columns={pastorColumns} data={data.withoutPastor} getRowId={(row) => String(row.parishId)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} onRowClick={(row) => { setDrill({ id: row.parishId, name: row.parishName }) }} emptyTitle="Every Parish Has A Pastor" /></SecondaryCard>
          <SecondaryCard title="Profile Completeness"><DataTable id="tblParishCompleteness" level="secondary" embedded columns={completenessColumns} data={data.profileCompleteness} getRowId={(row) => row.field} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Missing Fields" /></SecondaryCard>
          <SecondaryCard title="Deleted Without A Date"><DataTable id="tblParishDataQuality" level="secondary" embedded columns={qualityColumns} data={data.dataQuality} getRowId={(row) => String(row.parishId)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="Nothing To Review" emptyDescription="Every deleted parish has a recorded date." /></SecondaryCard>
        </Grid>
      ) : null}
      {view === 'directory' ? (
        <SecondaryCard title="Parish Directory">
          {directory.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(directory.error)}</Alert> : null}
          <DataTable id="tblParishDirectory" level="secondary" embedded columns={directoryColumns} data={directory.data?.items ?? []} getRowId={(row) => String(row.id)} hidePrint columnMenu={false} loading={directory.isLoading || directory.isFetching} onRowClick={(row) => { setDrill({ id: row.id, name: row.name }) }} server={{ total: directory.data?.totalCount ?? 0, state: directoryState, onStateChange: setDirectoryState }} emptyTitle="No Parishes Found" />
        </SecondaryCard>
      ) : null}
      <ParishDrilldownModal parishId={drill?.id} parishName={drill?.name} period={period} pageTitle={pageTitle} onClose={() => { setDrill(undefined) }} />
    </Stack>
  )
  //#endregion
}
