import { useEffect } from 'react'
import { KeyRound, LayoutDashboard } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack, WelcomeBanner } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PrimaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useSessionRefresh } from '../hooks/useDashboard'
import { DASHBOARD_PATHS, toRefreshedSession } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Donor app. It has no figures until the dashboards of a later Donor phase bring them from the API. It refreshes the session
 * (user, roles, menu) from the API when it opens, and links to Change Password, because the account menu of the layout is shared code.
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { token, login } = useSession()
  const session = useSessionRefresh()
  //#endregion

  //#region Effects
  // The menu and the rights of the role are kept as the API read them now.
  useEffect(() => {
    if (!token || !session.data) return
    const { user, roles, menu } = toRefreshedSession(token, session.data)
    login(token, user, roles, menu)
  }, [session.data, token, login])
  //#endregion

  //#region Handlers
  const openChangePassword = () => { void navigate(DASHBOARD_PATHS.changePassword) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        title={PAGE_TITLE}
        actions={<Button id="btnChangePassword" variant="outline" startIcon={<Icon as={KeyRound} />} onClick={openChangePassword}>Change Password</Button>}
      />
      <WelcomeBanner description="Here's what's happening with your giving." />
      <Show when={session.isError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(session.error)}</Alert>
      </Show>
      <PrimaryCard>
        <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Data Yet" description="The dashboard fills in with the donor figures of a later migration phase." />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
