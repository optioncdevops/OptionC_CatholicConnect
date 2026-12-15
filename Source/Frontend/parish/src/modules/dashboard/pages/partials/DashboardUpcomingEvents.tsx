import { Icon } from '@app/components/ui'
import { DateTile } from '@app/components/portal'
import { CalendarDays } from '@app/components/icons/fontAwesome'
import { CardLink, type RowListItem } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboardEvents } from '../../hooks/useDashboardContent'
import type { DashboardCalendarEntry } from '../../types/Dashboard.types'
import { calendarEventDetails, dateTileParts, eventDetails } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardBlock } from './DashboardBlock'

/** The parish calendar events a role without the Events page sees instead (the Member), already filtered to upcoming events. */
interface CalendarFallback {
  entries: readonly DashboardCalendarEntry[]
  isLoading: boolean
  error: unknown
}

/**
 * The upcoming parish events next to the liturgical celebrations: the published, upcoming events of the Events page's own action (visibility applied on the server), each a date badge, the title, a muted line
 * (time, venue, category) and View Details. Read only when the role's menu holds the Events page; a role without it but with the Parish Calendar page sees the calendar's own events (`calendar`, no View Details), and one with neither sees nothing here (no protected request is made). Loading, failure and empty states are the block's own.
 */
export function DashboardUpcomingEvents({ calendar }: { calendar?: CalendarFallback }) {
  //#region Hooks
  const access = useFeatureAccess(DASHBOARD_CONTENT_PATHS.events)
  const events = useDashboardEvents(access.canRead)
  //#endregion

  //#region Render
  if (!access.canRead) {
    if (!calendar) return null
    const calendarItems: RowListItem[] = calendar.entries.map((entry) => ({
      id: `${intToText(entry.sourceKind)}-${intToText(entry.sourceId)}-${entry.startDate}`,
      primary: entry.title,
      secondary: calendarEventDetails(entry),
      leading: <DateTile month={dateTileParts(entry.startDate).month} day={dateTileParts(entry.startDate).day} />,
    }))
    return <DashboardBlock id="blockDashboardEvents" title="Upcoming Parish Events" viewAllPath={DASHBOARD_CONTENT_PATHS.parishCalendar} viewAllLabel="View Calendar" isLoading={calendar.isLoading} error={calendar.error} items={calendarItems} emptyText="No upcoming parish events." icon={<Icon as={CalendarDays} size="sm" />} />
  }
  const items: RowListItem[] = (events.data ?? []).map((event) => ({
    id: intToText(event.id),
    primary: event.title,
    secondary: eventDetails(event),
    leading: <DateTile month={dateTileParts(event.startDate).month} day={dateTileParts(event.startDate).day} />,
    action: <CardLink id={`lnkDashboardEvent${intToText(event.id)}`} to="/view-event" state={{ id: event.id }} description={`View details of ${event.title}`}>View Details</CardLink>,
  }))
  return <DashboardBlock id="blockDashboardEvents" title="Upcoming Parish Events" viewAllPath={DASHBOARD_CONTENT_PATHS.events} viewAllLabel="View All Events" isLoading={events.isLoading} error={events.error} items={items} emptyText="No upcoming parish events." icon={<Icon as={CalendarDays} size="sm" />} />
  //#endregion
}
