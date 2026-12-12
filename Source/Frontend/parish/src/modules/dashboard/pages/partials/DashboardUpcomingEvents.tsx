import { Badge } from '@app/components/ui'
import { CardLink, type RowListItem } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboardEvents } from '../../hooks/useDashboardContent'
import { eventDetails, usMonthDay } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardBlock } from './DashboardBlock'

/**
 * The upcoming parish events next to the liturgical celebrations: the published, upcoming events of the Events page's own action (visibility applied on the server), each a date badge, the title, a muted line
 * (time, venue, category) and View Details. Read only when the role's menu holds the Events page; a role without it sees nothing here (no protected request is made). Loading, failure and empty states are the block's own.
 */
export function DashboardUpcomingEvents() {
  //#region Hooks
  const access = useFeatureAccess(DASHBOARD_CONTENT_PATHS.events)
  const events = useDashboardEvents(access.canRead)
  //#endregion

  //#region Render
  if (!access.canRead) return null
  const items: RowListItem[] = (events.data ?? []).map((event) => ({
    id: intToText(event.id),
    primary: event.title,
    secondary: eventDetails(event),
    leading: <Badge tone="primary">{usMonthDay(event.startDate)}</Badge>,
    action: <CardLink id={`lnkDashboardEvent${intToText(event.id)}`} to="/view-event" state={{ id: event.id }} description={`View details of ${event.title}`}>View Details</CardLink>,
  }))
  return <DashboardBlock id="blockDashboardEvents" title="Upcoming Parish Events" viewAllPath={DASHBOARD_CONTENT_PATHS.events} viewAllLabel="View All Events" isLoading={events.isLoading} error={events.error} items={items} emptyText="No upcoming events." />
  //#endregion
}
