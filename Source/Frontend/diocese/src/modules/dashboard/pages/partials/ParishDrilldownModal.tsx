import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Church, ClipboardList, FileText, History, Layers, UserRound } from '@app/components/icons/fontAwesome'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Stack, Text } from '@app/components/layout'
import { Alert, Icon, Modal, PageSpinner, PrimaryCard, TabPanel, Tabs } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useHealthParishDrilldown } from '../../hooks/useHealthDashboard'
import type { HealthPeriod, ParishDrilldown, ParishLifecycleEvent, PastorHistoryRow } from '../../types/HealthDashboard.types'
import { titleFromKey } from '../../utils/healthDashboardUtils'
import { HealthMissing } from './HealthMissing'

type DrilldownTab = 'profile' | 'history' | 'people' | 'activities' | 'gaps'

const TAB_ICONS = { profile: Church, history: History, people: UserRound, activities: Layers, gaps: ClipboardList } as const

const TABS: readonly { key: DrilldownTab; label: string }[] = [
  { key: 'profile', label: 'Profile' },
  { key: 'history', label: 'History' },
  { key: 'people', label: 'People And Ministries' },
  { key: 'activities', label: 'Activities' },
  { key: 'gaps', label: 'Not Recorded' },
]

const PAGE_SIZE = 5

export interface ParishDrilldownModalProps {
  parishId: number | undefined
  parishName?: string
  period: HealthPeriod
  pageTitle: string
  onClose: () => void
}

/** The detail of one parish, in its own tabs so nothing scrolls: the profile, the lifecycle and pastor history (filtered by the global period), the people and ministries, the activities and what has no source yet. */
export function ParishDrilldownModal({ parishId, parishName, period, pageTitle, onClose }: ParishDrilldownModalProps) {
  //#region States
  const [tab, setTab] = useState<DrilldownTab>('profile')
  //#endregion

  //#region Hooks
  const drilldown = useHealthParishDrilldown(parishId, period)
  //#endregion

  //#region Columns
  const eventColumns = useMemo<ColumnDef<ParishLifecycleEvent>[]>(() => [
    { id: 'type', header: 'Event', accessorFn: (row) => row.eventTypeName ?? String(row.eventType) },
    { id: 'effectiveOn', header: 'Effective', accessorFn: (row) => formatDate(row.effectiveOn) },
    { id: 'related', header: 'Surviving Parish', accessorFn: (row) => row.relatedParishName ?? '-' },
    { id: 'decree', header: 'Decree', accessorFn: (row) => row.decreeNote ?? '-' },
  ], [])
  const pastorColumns = useMemo<ColumnDef<PastorHistoryRow>[]>(() => [
    { id: 'person', header: 'Person', accessorFn: (row) => row.personName ?? '-' },
    { id: 'role', header: 'Role', accessorKey: 'role' },
    { id: 'from', header: 'From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'to', header: 'To', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : 'Ongoing') },
  ], [])
  const clergyColumns = useMemo<ColumnDef<ParishDrilldown['clergy'][number]>[]>(() => [
    { id: 'person', header: 'Priest Or Deacon', accessorFn: (row) => row.personName ?? '-' },
    { id: 'role', header: 'Role', accessorFn: (row) => row.role ?? '-' },
  ], [])
  const ministryColumns = useMemo<ColumnDef<ParishDrilldown['ministries'][number]>[]>(() => [
    { id: 'name', header: 'Ministry', accessorKey: 'name' },
    { id: 'kind', header: 'Kind', accessorFn: (row) => row.kind ?? '-' },
    { id: 'active', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive') },
  ], [])
  const activityColumns = useMemo<ColumnDef<ParishDrilldown['activities'][number]>[]>(() => [
    { id: 'title', header: 'Activity', accessorKey: 'title' },
    { id: 'startsAt', header: 'Starts', accessorFn: (row) => formatDateTime(row.startsAt) },
    { id: 'status', header: 'Status', accessorKey: 'status' },
  ], [])
  //#endregion

  //#region Render
  const data = drilldown.data
  const table = <T,>(id: string, columns: ColumnDef<T>[], rows: T[], empty: string) => (
    <DataTable id={id} level="secondary" embedded columns={columns} data={rows} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle={empty} />
  )
  return (
    <Modal id="dlgParishDrilldown" open={parishId !== undefined} onClose={onClose} title={parishName ?? 'Parish Details'} description="History follows the selected period." size="2xl">
      {drilldown.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(drilldown.error)}</Alert> : null}
      {drilldown.isLoading ? <PageSpinner /> : null}
      {data ? (
        <Stack gap={3}>
          <Tabs id="tabsParishDrilldown" wrap value={tab} onChange={setTab} items={TABS.map((item) => ({ key: item.key, id: `tabParish${item.key.charAt(0).toUpperCase()}${item.key.slice(1)}`, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> }))} />
          <TabPanel tabsId="tabsParishDrilldown" tabKey={tab} tabId={`tabParish${tab.charAt(0).toUpperCase()}${tab.slice(1)}`}>
            {tab === 'profile' ? (
              <PrimaryCard title="Parish Profile">
                <Grid cols={4} gap={3}>
                  {Object.entries(data.profile).map(([key, value]) => <Fact key={key} label={titleFromKey(key)} value={value === null ? undefined : String(value)} />)}
                </Grid>
              </PrimaryCard>
            ) : null}
            {tab === 'history' ? (
              <Grid cols={2} gap={3}>
                <PrimaryCard title="Establishment And Lifecycle">{table('tblParishLifecycle', eventColumns, data.lifecycleEvents, 'No Lifecycle Events Recorded')}</PrimaryCard>
                <PrimaryCard title="Pastor Assignments">{table('tblParishPastors', pastorColumns, data.pastors, 'No Assignments In This Period')}</PrimaryCard>
              </Grid>
            ) : null}
            {tab === 'people' ? (
              <Grid cols={3} gap={3}>
                <PrimaryCard title="Priests And Deacons">{table('tblParishClergy', clergyColumns, data.clergy, 'No Clergy Assigned')}</PrimaryCard>
                <PrimaryCard title="Parish Ministries">{table('tblParishMinistries', ministryColumns, data.ministries, 'No Ministries')}</PrimaryCard>
                <PrimaryCard title="Religious Communities Serving">
                  {data.congregations.length === 0 ? <Text tone="muted">No religious institute is recorded as serving this parish.</Text> : <Stack gap={1}>{data.congregations.map((item) => <Text key={item.name}>{item.name}</Text>)}</Stack>}
                </PrimaryCard>
              </Grid>
            ) : null}
            {tab === 'activities' ? <PrimaryCard title="Latest Pastoral Activities">{table('tblParishActivities', activityColumns, data.activities, 'No Activities')}</PrimaryCard> : null}
            {tab === 'gaps' ? (
              <PrimaryCard title="Not Recorded In The System">
                {data.gaps.length === 0 ? <Text tone="muted">Every section has a data source.</Text> : <Stack gap={2}>{data.gaps.map((gap) => <Text key={gap} size="sm"><Icon as={FileText} size="sm" /> {gap}</Text>)}</Stack>}
              </PrimaryCard>
            ) : null}
          </TabPanel>
        </Stack>
      ) : null}
      {!drilldown.isLoading && !data && !drilldown.isError ? <HealthMissing /> : null}
    </Modal>
  )
  //#endregion
}
