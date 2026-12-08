import { Fragment, type ReactNode } from 'react'
import { Stack } from '@app/components/layout'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { useSession } from '@app/stores/sessionStore'
import { useDashboard } from '../hooks/useDashboard'
import { DASHBOARD_SECTION_ORDER, type DashboardSectionKey } from '../utils/dashboardSections'
import { DashboardAdministration } from './partials/DashboardAdministration'
import { DashboardParishLife } from './partials/DashboardParishLife'
import { DashboardQuickAccess } from './partials/DashboardQuickAccess'
import { DashboardSpiritual } from './partials/DashboardSpiritual'
import { DashboardWelcome } from './partials/DashboardWelcome'

const PAGE_TITLE = 'Dashboard'

/**
 * The Home Dashboard of the Parish app (legacy `dashboard`, P76), in four sections drawn in the order of `DASHBOARD_SECTION_ORDER` after a compact welcome: the Spiritual Dashboard, Parish Life, Parish
 * Administration and Quick Access (the supplementary navigation, last, just above the footer). The order is the application's; what each part shows follows the role's menu and rights, the parish's data and the content that is available. Each part loads and
 * fails on its own (its own request, skeleton and alert), so a failure of one never hides another: the administrative request is the existing `Dashboard/GetDashboard`,
 * unchanged. The welcome row is neutral (no time-of-day greeting) because the Parish API sends no parish time zone to the browser.
 */
export default function DashboardPage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const dashboard = useDashboard()
  const user = useSession((state) => state.user)
  //#endregion

  //#region Render
  const parish = dashboard.data?.parish
  const announcementsAllowed = dashboard.data?.access.canReadAnnouncements === true

  const sections: Record<DashboardSectionKey, ReactNode> = {
    spiritual: <DashboardSpiritual pastorName={parish?.pastorName} />,
    parishLife: (
      <DashboardParishLife
        announcements={announcementsAllowed ? dashboard.data?.announcements : undefined}
        announcementsLoading={dashboard.isLoading}
        announcementsError={dashboard.error}
      />
    ),
    quickAccess: <DashboardQuickAccess />,
    administration: <DashboardAdministration data={dashboard.data} isLoading={dashboard.isLoading} error={dashboard.error} />,
  }

  return (
    <Stack gap={5}>
      <DashboardWelcome parishName={parish?.parishName ?? user?.parishName ?? PAGE_TITLE} userName={user?.name} />
      {DASHBOARD_SECTION_ORDER.map((key) => <Fragment key={key}>{sections[key]}</Fragment>)}
    </Stack>
  )
  //#endregion
}
