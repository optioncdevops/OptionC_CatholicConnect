import { useEffect } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { PageToolbar } from '@app/components/workspace'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { useSession } from '@app/stores/sessionStore'
import { useSessionRefresh } from '../hooks/useDashboard'
import { DASHBOARD_ROLES, toRefreshedSession } from '../utils/dashboardUtils'
import { AdminDashboardView } from './partials/AdminDashboardView'
import { DonorDashboardView } from './partials/DonorDashboardView'
import { SuperAdminDashboardView } from './partials/SuperAdminDashboardView'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Donor app (`/` and `/dashboard`), by the role of the session: the Donor dashboard (role 3), the Admin dashboard (role 2)
 * or the Super Admin counters (role 1). It refreshes the session (user, roles, menu) from the API when it opens. Change Password is in the
 * account menu of the layout (`appConfig.changePasswordPath`). The API checks the role again on every call.
 */
export default function DashboardPage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const { token, login } = useSession()
  const roleId = useSession((state) => state.user?.roleId)
  const organizationName = useSession((state) => state.user?.organizationName)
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

  //#region Render
  return (
    <Stack gap={5}>
      <PageToolbar id="txtPageTitle" caption={formatLongDate(todayIsoDate())} title={organizationName ?? PAGE_TITLE} description={roleId === DASHBOARD_ROLES.donor ? "Here's what's happening with your giving." : undefined} />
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
