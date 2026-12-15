import { Stack } from '@app/components/layout'
import { SplitColumns } from '@app/components/portal'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { useSession } from '@app/stores/sessionStore'
import { useDashboard } from '../hooks/useDashboard'
import { DashboardLiturgicalOverview } from './partials/DashboardLiturgicalOverview'
import { DashboardParishLife } from './partials/DashboardParishLife'
import { DashboardPastorMessage } from './partials/DashboardPastorMessage'
import { DashboardQuickAccess } from './partials/DashboardQuickAccess'
import { DashboardSpiritual } from './partials/DashboardSpiritual'
import { DashboardWelcome } from './partials/DashboardWelcome'

const PAGE_TITLE = 'Dashboard'

/**
 * The Member Dashboard of the Parish app, drawn for the system Member role, in this order: the personalized welcome, the light Liturgical Overview (season, week, cycle, color, the next Mass line), Spiritual Life (Today in the Church, Saint and Prayer
 * of the Day), the Message from the Pastor, Parish Life (the calendar and activities, the communication) and Quick Access last. It carries no Parish Administration (no counts, administrative lists or parish record) and no write control. The
 * welcome takes the member's name and the parish name from the session. The only request to `Dashboard/GetDashboard` is for the parish announcements and the pastor's name, the two things a member section needs from it; nothing else of its
 * response is drawn. Each section loads and fails on its own.
 */
export function MemberDashboard() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const dashboard = useDashboard()
  const user = useSession((state) => state.user)
  //#endregion

  //#region Render
  const parish = dashboard.data?.parish

  return (
    <Stack gap={6}>
      <SplitColumns id="gridDashboardOpening" center left={<DashboardWelcome parishName={user?.parishName ?? parish?.parishName ?? PAGE_TITLE} userName={user?.name} />} right={<DashboardLiturgicalOverview />} />
      <DashboardSpiritual />
      <DashboardPastorMessage pastorName={parish?.pastorName} />
      <DashboardParishLife />
      <DashboardQuickAccess />
    </Stack>
  )
  //#endregion
}
