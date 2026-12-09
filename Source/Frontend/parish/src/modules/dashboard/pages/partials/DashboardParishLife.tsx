import { Badge } from '@app/components/ui'
import { Card, CardLink, FeedColumns, type RowListItem } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useDashboardEvents, useDashboardNews } from '../../hooks/useDashboardContent'
import type { DashboardAnnouncement } from '../../types/Dashboard.types'
import { eventDetails, usDate, usMonthDay } from '../../utils/dashboardContentUtils'
import { DASHBOARD_PATHS } from '../../utils/dashboardUtils'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardBlock } from './DashboardBlock'

interface DashboardParishLifeProps {
  /** The announcements of the administrative request (the existing source), or undefined when the role may not read them. */
  announcements?: readonly DashboardAnnouncement[]
  announcementsLoading: boolean
  announcementsError: unknown
}

/**
 * Parish Life: the upcoming events, the announcements and the latest news as three feeds side by side with thin rules between them (stacked on a narrow screen), every row a date badge, a title and a muted line, each with its own loading, error and empty state. The events and the news come
 * from the Events and News pages' own actions (visibility applied on the server; the events are the published, upcoming ones, the news the published ones that have not expired) and are read only
 * when the role's menu holds the page; the announcements are the ones the administrative request already carried (no second request). A block the role may not read is left out, and the panel is
 * left out when none is left.
 */
export function DashboardParishLife({ announcements, announcementsLoading, announcementsError }: DashboardParishLifeProps) {
  //#region Hooks
  const eventsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.events)
  const newsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.news)
  const events = useDashboardEvents(eventsAccess.canRead)
  const news = useDashboardNews(newsAccess.canRead)
  //#endregion

  //#region Render
  const showAnnouncements = announcements !== undefined || announcementsLoading
  if (!eventsAccess.canRead && !newsAccess.canRead && !showAnnouncements) return null

  const eventItems: RowListItem[] = (events.data ?? []).map((event) => ({
    id: intToText(event.id),
    primary: event.title,
    secondary: eventDetails(event),
    leading: <Badge tone="primary">{usMonthDay(event.startDate)}</Badge>,
    action: <CardLink id={`lnkDashboardEvent${intToText(event.id)}`} to="/view-event" state={{ id: event.id }} description={`View details of ${event.title}`}>View Details</CardLink>,
  }))
  const announcementItems: RowListItem[] = (announcements ?? []).map((item) => ({ id: intToText(item.id), primary: item.title, secondary: `From ${usDate(item.dateFrom)}`, leading: <Badge tone="neutral">{usMonthDay(item.dateFrom)}</Badge> }))
  const newsItems: RowListItem[] = (news.data ?? []).map((item) => ({
    id: intToText(item.id),
    primary: item.title,
    secondary: joinFilled([usDate(item.newsDate), item.categoryName], ' · '),
    leading: <Badge tone="neutral">{usMonthDay(item.newsDate)}</Badge>,
    action: <CardLink id={`lnkDashboardNews${intToText(item.id)}`} to="/view-news" state={{ id: item.id }} description={`Read more about ${item.title}`}>Read More</CardLink>,
  }))
  const visible = [eventsAccess.canRead, showAnnouncements, newsAccess.canRead].filter(Boolean).length

  return (
    <Card id="cardDashboardParishLife" title="Parish Life" header="band">
      <FeedColumns id="feedDashboardParishLife" count={visible}>
        {eventsAccess.canRead ? (
          <DashboardBlock id="blockDashboardEvents" title="Upcoming Events" viewAllPath={DASHBOARD_CONTENT_PATHS.events} isLoading={events.isLoading} error={events.error} items={eventItems} emptyText="No upcoming events." />
        ) : null}
        {showAnnouncements ? (
          <DashboardBlock id="cardDashboardAnnouncements" title="Announcements" viewAllPath={DASHBOARD_PATHS.announcements} isLoading={announcementsLoading} error={announcementsError} items={announcementItems} emptyText="No current announcements." />
        ) : null}
        {newsAccess.canRead ? (
          <DashboardBlock id="blockDashboardNews" title="News & Updates" viewAllPath={DASHBOARD_CONTENT_PATHS.news} isLoading={news.isLoading} error={news.error} items={newsItems} emptyText="No news to show." />
        ) : null}
      </FeedColumns>
    </Card>
  )
  //#endregion
}
