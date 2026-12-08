import { ClipboardCheck, Clock, Inbox, UserCheck, UserPlus, UsersRound } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard, DonutChartCard } from '@app/components/charts'
import { Grid, PageHeader, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Icon, PageSpinner } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { featureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboard } from '../hooks/useDashboard'
import { DASHBOARD_PATHS, TASK_KINDS, decisionsOfYear, receivedByMonth, stagesChart } from '../utils/dashboardUtils'
import { ActivityCard } from './partials/ActivityCard'
import { StaffCard } from './partials/StaffCard'
import { TasksCard } from './partials/TasksCard'

const PAGE_TITLE = 'Dashboard'

/**
 * Dashboard: the figures, seminarians by stage, admissions by month, staff, tasks and recent activity of the seminary, read in one call. A section is shown
 * only when the person's menu holds its page (this only hides sections: the API checks every right again on the pages themselves).
 */
export default function DashboardPage() {
  //#region Hooks
  const { data, isLoading, error } = useDashboard()
  const menu = useSession((state) => state.menu)
  //#endregion

  //#region Functions
  const can = (path: string) => featureAccess(menu, path).canRead
  const admissions = can(DASHBOARD_PATHS.admissions)
  const seminarians = can(DASHBOARD_PATHS.seminarians)
  const staffRights = can(DASHBOARD_PATHS.staff)
  const auditLog = can(DASHBOARD_PATHS.auditLog)
  const taskKinds = TASK_KINDS.filter((k) => can(k.to))
  const figures = data?.figures
  //#endregion

  //#region Render
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <Grid cols="kpi">
          <Show when={seminarians}>
            <StatCard id="lnkStatActive" label="Active Seminarians" value={intToText(figures?.activeSeminarians)} muted={!figures?.activeSeminarians} icon={<Icon as={UsersRound} />} to={DASHBOARD_PATHS.seminarians} />
            <StatCard id="lnkStatOnLeave" label="On Leave" value={intToText(figures?.onLeaveSeminarians)} muted={!figures?.onLeaveSeminarians} icon={<Icon as={Clock} />} tone="warning" to={DASHBOARD_PATHS.seminarians} />
          </Show>
          <Show when={admissions}>
            <StatCard id="lnkStatNew" label="New Applications" value={intToText(figures?.applicationsNew)} muted={!figures?.applicationsNew} icon={<Icon as={Inbox} />} tone="info" to={DASHBOARD_PATHS.admissions} />
            <StatCard id="lnkStatMissing" label="Missing Items" value={intToText(figures?.applicationsMissingItems)} muted={!figures?.applicationsMissingItems} icon={<Icon as={UserPlus} />} tone="danger" to={DASHBOARD_PATHS.admissions} />
            <StatCard id="lnkStatReady" label="Ready Applications" value={intToText(figures?.applicationsReady)} muted={!figures?.applicationsReady} icon={<Icon as={ClipboardCheck} />} to={DASHBOARD_PATHS.admissions} />
          </Show>
          <Show when={staffRights}>
            <StatCard id="lnkStatStaff" label="Active Staff" value={intToText(figures?.activeStaff)} muted={!figures?.activeStaff} icon={<Icon as={UserCheck} />} to={DASHBOARD_PATHS.staff} />
          </Show>
        </Grid>
        <Grid cols={2}>
          <Show when={seminarians}>
            <BarChartCard title="Seminarians By Stage" description="Active seminarians in each formation stage." data={stagesChart(data?.stages ?? [])} emptyTitle="No Active Seminarians" />
          </Show>
          <Show when={admissions}>
            <BarChartCard title="Applications Received By Month" description="Applications received this academic year." data={receivedByMonth(data?.admissions ?? [])} emptyTitle="No Applications This Year" />
            <DonutChartCard title="Admission Decisions" description="Applications accepted and returned this academic year." totalLabel="Decided" data={decisionsOfYear(data?.admissions ?? [])} emptyTitle="No Decisions This Year" />
          </Show>
          <Show when={taskKinds.length > 0}>
            <TasksCard kinds={taskKinds} counts={data?.taskCounts ?? []} tasks={data?.tasks ?? []} />
          </Show>
        </Grid>
        <Grid cols="2-1">
          <Show when={staffRights}>
            <StaffCard staff={data?.staff ?? []} total={figures?.activeStaff ?? 0} />
          </Show>
          <Show when={auditLog}>
            <ActivityCard activity={data?.activity ?? []} />
          </Show>
        </Grid>
      </Show>
    </Stack>
  )
  //#endregion
}
