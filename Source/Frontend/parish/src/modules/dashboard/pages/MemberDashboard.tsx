import { Fragment, type ReactNode } from 'react'
import { Stack } from '@app/components/layout'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { useSession } from '@app/stores/sessionStore'
import { useDashboard } from '../hooks/useDashboard'
import { DASHBOARD_SECTION_ORDER, type DashboardSectionKey } from '../utils/dashboardSections'
import { DashboardParishLife } from './partials/DashboardParishLife'
import { DashboardQuickAccess } from './partials/DashboardQuickAccess'
import { DashboardSpiritual } from './partials/DashboardSpiritual'
import { DashboardWelcome } from './partials/DashboardWelcome'

const PAGE_TITLE = 'Dashboard'

/**
 * The Member Dashboard of the Parish app, drawn for the system Member role: the sections of `DASHBOARD_SECTION_ORDER` (Spiritual Dashboard, Parish Life, Quick Access last, just above
 * the footer); the compact welcome is the first row inside the Spiritual Dashboard panel. It carries no Parish Administration (no counts, administrative lists or parish record) and no write control. The welcome takes the member's name and the parish name from the session. The only
 * request to `Dashboard/GetDashboard` is for the parish announcements and the pastor's name, the two things a member section needs from it; nothing else of its response is drawn. Each section loads and fails on its own.
 */
export function MemberDashboard() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const dashboard = useDashboard()
  const user = useSession((state) => state.user)
  //#endregion

  //#region Render
  const parish = dashboard.data?.parish
  const announcementsAllowed = dashboard.data?.access.canReadAnnouncements === true

  const sections: Record<DashboardSectionKey, ReactNode> = {
    spiritual: <DashboardSpiritual pastorName={parish?.pastorName} welcome={<DashboardWelcome parishName={user?.parishName ?? parish?.parishName ?? PAGE_TITLE} userName={user?.name} />} />,
    parishLife: (
      <DashboardParishLife
        announcements={announcementsAllowed ? dashboard.data?.announcements : undefined}
        announcementsLoading={dashboard.isLoading}
        announcementsError={dashboard.error}
      />
    ),
    quickAccess: <DashboardQuickAccess />,
  }

  return (
    <Stack gap={5}>
      {DASHBOARD_SECTION_ORDER.map((key) => <Fragment key={key}>{sections[key]}</Fragment>)}
    </Stack>
  )
  //#endregion
}
