import { ArrowLeft, CalendarDays, Info, NotebookPen, Plus } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useMeetingOptions } from '../hooks/useMeetings'
import type { MeetingKind, MeetingTabKey } from '../types/Meeting.types'
import { MEETING_KINDS, MEETING_TABS, meetingStateFrom, meetingTabTarget } from '../utils/meetingUtils'
import { MeetingsTable } from './partials/MeetingsTable'

/** The icon of each tab of the ministry (F-25; the same as on its edit page). */
const TAB_ICONS: Readonly<Record<MeetingTabKey, AppIconComponent>> = { details: Info, meetings: NotebookPen, activities: CalendarDays }

/**
 * The minutes of meeting of one council, association or community (`/ministry-meetings`, the ministry in `location.state`; legacy the Minutes Of Meeting tab
 * of each form), opened from the Meetings item of that page's list or the Meetings tab of the ministry (owner request 2026-12-22: the tabs Details, Meetings
 * and Activities join the edit page, this page and the ministry's activities page; each tab is its own route). The right is the ministry page's (decision P44); an inactive ministry keeps its meetings
 * read only.
 */
export default function MinistryMeetingsPage() {
  const { state } = useLocation()
  const route = meetingStateFrom(state)
  if (!route) return <Navigate to="/councils" replace />
  return <MinistryMeetings key={`${route.kind}-${String(route.ministryId)}`} kind={route.kind} ministryId={route.ministryId} />
}

/** The page of one ministry; keyed by the ministry, so another ministry starts with a fresh table state. */
function MinistryMeetings({ kind, ministryId }: { kind: MeetingKind; ministryId: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = MEETING_KINDS[kind]
  const access = useFeatureAccess(config.menuPath)
  const options = useMeetingOptions(kind, ministryId)
  //#endregion

  //#region Handlers
  const openTab = (key: MeetingTabKey) => {
    if (key === 'meetings') return
    const target = meetingTabTarget(kind, ministryId, key)
    void navigate(target.path, { state: target.state })
  }
  //#endregion

  //#region Render
  const pageTitle = options.data ? `${options.data.ministry.name} Meetings` : 'Meetings'
  if (options.isLoading) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        actions={
          <Row gap={2}>
            <Button id="btnBackToList" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(config.menuPath) }}>Back</Button>
            <Show when={access.canWrite && options.data.ministry.isActive}>
              <Button id="btnAddMeeting" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-meeting', { state: { kind, ministryId } }) }}>Add Meeting</Button>
            </Show>
          </Row>
        }
      />
      <Tabs id="tabsMinistry" items={MEETING_TABS.map((tab) => ({ ...tab, icon: <Icon as={TAB_ICONS[tab.key]} /> }))} value="meetings" onChange={openTab} />
      <Show when={!options.data.ministry.isActive}>
        <Alert tone="info" title={pageTitle}>This group is inactive, so its meetings are read only.</Alert>
      </Show>
      <MeetingsTable kind={kind} ministryId={ministryId} canWrite={access.canWrite && options.data.ministry.isActive} pageTitle={pageTitle} />
    </Stack>
  )
  //#endregion
}
