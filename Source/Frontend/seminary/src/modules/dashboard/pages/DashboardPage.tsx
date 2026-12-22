import { ClipboardCheck, Clock, Inbox, UserCheck, UserPlus, UsersRound } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard, DonutChartCard } from '@app/components/charts'
import { Grid, PageHeader, Show, Stack, MetricBar } from '@app/components/layout'
import { CardLink, KpiCard } from '@app/components/workspace'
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
        <MetricBar>
          <Show when={seminarians}>
            <KpiCard id="crdStatActive" label="Active Seminarians" value={intToText(figures?.activeSeminarians)} zero={!figures?.activeSeminarians} tone="primary" icon={<Icon as={UsersRound} size="lg" />}
              actions={<CardLink id="lnkStatActive" to={DASHBOARD_PATHS.seminarians} arrow outline description="View all active seminarians">View All</CardLink>} />
            <KpiCard id="crdStatOnLeave" label="On Leave" value={intToText(figures?.onLeaveSeminarians)} zero={!figures?.onLeaveSeminarians} tone="warning" icon={<Icon as={Clock} size="lg" />}
              actions={<CardLink id="lnkStatOnLeave" to={DASHBOARD_PATHS.seminarians} arrow outline description="View all seminarians on leave">View All</CardLink>} />
          </Show>
          <Show when={admissions}>
            <KpiCard id="crdStatNew" label="New Applications" value={intToText(figures?.applicationsNew)} zero={!figures?.applicationsNew} tone="info" icon={<Icon as={Inbox} size="lg" />}
              actions={<CardLink id="lnkStatNew" to={DASHBOARD_PATHS.admissions} arrow outline description="View all new applications">View All</CardLink>} />
            <KpiCard id="crdStatMissing" label="Missing Items" value={intToText(figures?.applicationsMissingItems)} zero={!figures?.applicationsMissingItems} tone="danger" icon={<Icon as={UserPlus} size="lg" />}
              actions={<CardLink id="lnkStatMissing" to={DASHBOARD_PATHS.admissions} arrow outline description="View all missing items">View All</CardLink>} />
            <KpiCard id="crdStatReady" label="Ready Applications" value={intToText(figures?.applicationsReady)} zero={!figures?.applicationsReady} tone="success" icon={<Icon as={ClipboardCheck} size="lg" />}
              actions={<CardLink id="lnkStatReady" to={DASHBOARD_PATHS.admissions} arrow outline description="View all ready applications">View All</CardLink>} />
          </Show>
          <Show when={staffRights}>
            <KpiCard id="crdStatStaff" label="Active Staff" value={intToText(figures?.activeStaff)} zero={!figures?.activeStaff} tone="primary" icon={<Icon as={UserCheck} size="lg" />}
              actions={<CardLink id="lnkStatStaff" to={DASHBOARD_PATHS.staff} arrow outline description="View all active staff">View All</CardLink>} />
          </Show>
        </MetricBar>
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
        <Grid cols={1}>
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
