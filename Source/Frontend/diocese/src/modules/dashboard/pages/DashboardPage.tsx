import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Show, Stack, WelcomeBanner } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import { useDashboard } from '../hooks/useDashboard'
import { DASHBOARD_TITLE } from '../utils/dashboardUtils'
import { DashboardContent } from './partials/DashboardContent'

/** Placeholders shown in the count grid while the dashboard loads. */
const SKELETON_CARDS = Array.from({ length: 8 }, (_, index) => index)

/**
 * The dashboard of the Diocese app (legacy dashboard): the counts of the diocese, the upcoming birthdays and the jubilees of the year (only for a role that may see people), the
 * Bishop's Message and the latest announcements. Everything is of the signed-in user's diocese. A failed load shows an alert titled with the page title.
 */
export default function DashboardPage() {
  //#region Hooks
  const dashboard = useDashboard()
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <WelcomeBanner description="Here's what's happening across your diocese." />
      <PageHeader id="txtPageTitle" title={DASHBOARD_TITLE} />
      <Show when={dashboard.error}>
        <Alert tone="danger" title={DASHBOARD_TITLE}>{errorMessage(dashboard.error)}</Alert>
      </Show>
      <Show when={dashboard.isLoading}>
        <Grid cols={4}>
          {SKELETON_CARDS.map((index) => <Skeleton key={index} height="lg" />)}
        </Grid>
      </Show>
      {dashboard.data ? <DashboardContent data={dashboard.data} /> : null}
    </Stack>
  )
  //#endregion
}
