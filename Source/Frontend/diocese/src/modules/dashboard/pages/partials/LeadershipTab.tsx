import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Row, Stack, Text } from '@app/components/layout'
import { Select } from '@app/components/formControls'
import { Alert, PageSpinner, SegmentedControl } from '@app/components/ui'
import { useHealthLeadership } from '../../hooks/useHealthDashboard'
import type { HealthPeriod } from '../../types/HealthDashboard.types'
import { toAppointmentEntry } from '../../utils/healthDashboardUtils'
import { ParishPriestHistoryView } from './ParishPriestHistoryView'
import { CongregationHistoryView } from './CongregationHistoryView'
import { CurrentHoldersView } from './CurrentHoldersView'
import { HistoryTimelineView } from './HistoryTimelineView'

type LeadershipView = 'current' | 'timeline' | 'pastors' | 'congregations'

const VIEWS = [
  { key: 'current', id: 'segLeadershipCurrent', label: 'Current Office Holders' },
  { key: 'timeline', id: 'segLeadershipTimeline', label: 'Leadership Timeline' },
  { key: 'pastors', id: 'segLeadershipPastors', label: 'Parish Priest History' },
  { key: 'congregations', id: 'segLeadershipCongregations', label: 'Congregation History' },
] as const

/** Entries on one page of a timeline: six fit the screen beside the details. */
const TIMELINE_PAGE_SIZE = 6

export interface LeadershipTabProps {
  period: HealthPeriod
  pageTitle: string
}

/**
 * Leadership & Historical Records: who holds each diocesan office now, the chronological timeline of every appointment that overlaps the selected period (a former holder stays listed), the pastor and
 * administrator history of the parishes, and the offices with no holder. Six rows to a page, so the tab never scrolls. Before an appointment is recorded, the holders set on Diocese Details are shown as
 * "Not recorded" and the history starts from the first recorded row.
 */
export function LeadershipTab({ period, pageTitle }: LeadershipTabProps) {
  //#region States
  const [view, setView] = useState<LeadershipView>('current')
  const [timelineState, setTimelineState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: TIMELINE_PAGE_SIZE })
  const [role, setRole] = useState('Diocesan Bishop')
  //#endregion

  //#region Hooks
  const leadership = useHealthLeadership({ ...period, designation: role, pageNumber: timelineState.pageIndex + 1, pageSize: timelineState.pageSize }, true)
  //#endregion

  //#region Columns
  //#endregion

  //#region Render
  const data = leadership.data
  const roleFilter = (
    <Row gap={2}>
      <Text size="sm" weight="semibold">Role</Text>
      <Select id="ddlLeadershipRole" label="Role" hideLabel compact placeholder="Select role" clearable={false} searchable={false} options={(data?.roles ?? [role]).map((name) => ({ value: name, label: name }))} value={role} onChange={(value) => { if (value) { setRole(value); setTimelineState({ ...timelineState, pageIndex: 0 }) } }} />
    </Row>
  )
  return (
    <Stack gap={3}>
      <SegmentedControl id="segLeadershipView" label="Leadership View" items={[...VIEWS]} value={view} onChange={setView} />
      {leadership.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(leadership.error)}</Alert> : null}
      {leadership.isLoading ? <PageSpinner /> : null}
      {data && view === 'current' ? <CurrentHoldersView holders={data.current} /> : null}
      {data && view === 'timeline' ? (
        <HistoryTimelineView id="tlLeadership" title="Leadership Timeline" ariaLabel="Leadership Timeline" actions={roleFilter} countLabel={`${String(data.timeline.totalCount)} ${data.timeline.totalCount === 1 ? 'Appointment' : 'Appointments'}`} entries={data.timeline.items.map(toAppointmentEntry)} totalCount={data.timeline.totalCount} pageIndex={timelineState.pageIndex} pageSize={timelineState.pageSize} loading={leadership.isFetching} onPageChange={(pageIndex) => { setTimelineState({ ...timelineState, pageIndex }) }} emptyText="No appointments in this period. Appointments are kept from the day they are recorded; earlier ones can be added with their decree." />
      ) : null}
      {view === 'pastors' ? <ParishPriestHistoryView period={period} pageTitle={pageTitle} /> : null}
      {view === 'congregations' ? <CongregationHistoryView pageTitle={pageTitle} /> : null}
    </Stack>
  )
  //#endregion
}
