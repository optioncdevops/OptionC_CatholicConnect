import { useEffect } from 'react'
import { KeyRound } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack, WelcomeBanner } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useSessionRefresh } from '../hooks/useDashboard'
import { DASHBOARD_PATHS, DASHBOARD_ROLES, toRefreshedSession } from '../utils/dashboardUtils'
import { AdminDashboardView } from './partials/AdminDashboardView'
import { DonorDashboardView } from './partials/DonorDashboardView'
import { SuperAdminDashboardView } from './partials/SuperAdminDashboardView'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Donor app (`/` and `/dashboard`), by the role of the session: the Donor dashboard (role 3), the Admin dashboard (role 2)
 * or the Super Admin counters (role 1). It refreshes the session (user, roles, menu) from the API when it opens, and links to Change Password,
 * because the account menu of the layout is shared code. The API checks the role again on every call.
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { token, login } = useSession()
  const roleId = useSession((state) => state.user?.roleId)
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
      <Show when={roleId === DASHBOARD_ROLES.donor}>
        <DonorDashboardView pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={roleId === DASHBOARD_ROLES.admin}>
        <AdminDashboardView pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={roleId === DASHBOARD_ROLES.superAdmin}>
        <SuperAdminDashboardView pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}
