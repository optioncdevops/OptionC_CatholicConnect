import { Church, UserPlus } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Show, Stack, WelcomeBanner } from '@app/components/layout'
import { Alert, Button, Icon, Skeleton } from '@app/components/ui'
import { useDashboard } from '../hooks/useDashboard'
import { DASHBOARD_TITLE } from '../utils/dashboardUtils'
import { DashboardContent } from './partials/DashboardContent'


/**
 * The dashboard of the Diocese app (legacy dashboard): the counts of the diocese, the upcoming birthdays and the jubilees of the year (only for a role that may see people), the
 * Bishop's Message and the latest announcements. Everything is of the signed-in user's diocese. A failed load shows an alert titled with the page title.
 */
export default function DashboardPage() {
  //#region Hooks
  const dashboard = useDashboard()
  const navigate = useNavigate()
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={DASHBOARD_TITLE} />
      <WelcomeBanner description="Here's what's happening across your diocese.">
        <Button id="btnQuickAddParish" variant="primary" startIcon={<Icon as={Church} />} onClick={() => { void navigate('/add-parish') }}>Add Parish</Button>
        <Button id="btnQuickAddPastor" variant="outline" startIcon={<Icon as={UserPlus} />} onClick={() => { void navigate('/add-priest') }}>Add Pastor</Button>
      </WelcomeBanner>
      <Show when={dashboard.error}>
        <Alert tone="danger" title={DASHBOARD_TITLE}>{errorMessage(dashboard.error)}</Alert>
      </Show>
      <Show when={dashboard.isLoading}>
        <Grid cols="2-1" gap={5}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      </Show>
      {dashboard.data ? <DashboardContent data={dashboard.data} /> : null}
    </Stack>
  )
  //#endregion
}
