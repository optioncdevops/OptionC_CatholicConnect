import { ArrowLeft, CalendarDays, Info, NotebookPen, Plus } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useActivityOptions } from '../hooks/useActivities'
import type { ActivityKind, ActivityTabKey } from '../types/Activity.types'
import { ACTIVITY_PARENTS, activityStateFrom, activityTabTarget, activityTabs } from '../utils/activityUtils'
import { ActivitiesTable } from './partials/ActivitiesTable'

/** The icon of each tab of the parent (F-25; the same as on its edit page). */
const TAB_ICONS: Readonly<Record<ActivityTabKey, AppIconComponent>> = { details: Info, meetings: NotebookPen, activities: CalendarDays }

/**
 * The activities of one council, association, community or program (`/parent-activities`, the parent in `location.state`; legacy the
 * Activities tab of each form), opened from the Activities item of that page's list or the Activities tab of the parent (owner request 2026-12-22: the tabs
 * Details, Meetings (not for a program) and Activities join the parent's edit page, its meetings page and this page; each tab is its own route). The right is the parent page's (decision P44); an inactive parent keeps
 * its activities read only.
 */
export default function ParentActivitiesPage() {
  const { state } = useLocation()
  const route = activityStateFrom(state)
  if (!route || route.kind === 'church' || route.parentId === undefined) return <Navigate to="/activities" replace />
  return <ParentActivities key={`${route.kind}-${String(route.parentId)}`} kind={route.kind} parentId={route.parentId} />
}

/** The page of one parent; keyed by the parent, so another parent starts with a fresh table state. */
function ParentActivities({ kind, parentId }: { kind: ActivityKind; parentId: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = ACTIVITY_PARENTS[kind]
  const access = useFeatureAccess(config.menuPath)
  const options = useActivityOptions(kind, parentId)
  //#endregion

  //#region Handlers
  const openTab = (key: ActivityTabKey) => {
    if (key === 'activities') return
    const target = activityTabTarget(kind, parentId, key)
    void navigate(target.path, { state: target.state })
  }
  //#endregion

  //#region Render
  const pageTitle = options.data ? `${options.data.parent.name} Activities` : 'Activities'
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
            <Show when={access.canWrite && options.data.parent.isActive}>
              <Button id="btnAddActivity" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-activity', { state: { kind, parentId } }) }}>Add Activity</Button>
            </Show>
          </Row>
        }
      />
      <Tabs id={kind === 'program' ? 'tabsProgram' : 'tabsMinistry'} items={activityTabs(kind).map((tab) => ({ ...tab, icon: <Icon as={TAB_ICONS[tab.key]} /> }))} value="activities" onChange={openTab} />
      <Show when={!options.data.parent.isActive}>
        <Alert tone="info" title={pageTitle}>This group is inactive, so its activities are read only.</Alert>
      </Show>
      <ActivitiesTable kind={kind} parentId={parentId} canWrite={access.canWrite && options.data.parent.isActive} pageTitle={pageTitle} />
    </Stack>
  )
  //#endregion
}
