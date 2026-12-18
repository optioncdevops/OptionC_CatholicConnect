import { Grid, Stack } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import { DateTile, PortalCard, SectionHeading } from '@app/components/portal'
import { CalendarDays, MessageSquareText } from '@app/components/icons/fontAwesome'
import { CardLink, type RowListItem } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useDashboardCalendar, useDashboardLiturgy, useDashboardNews } from '../../hooks/useDashboardContent'
import { useParishMoment } from '../../hooks/useParishMoment'
import { calendarEvents, dateTileParts, usDate } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS, DASHBOARD_LIMITS } from '../../validators/Dashboard.validator'
import { DashboardAnnouncements } from './DashboardAnnouncements'
import { DashboardFeedCard } from './DashboardFeedCard'
import { DashboardCelebrations } from './DashboardCelebrations'
import { DashboardParishWeek } from './DashboardParishWeek'
import { DashboardUpcomingEvents } from './DashboardUpcomingEvents'


/**
 * Parish Life: its own labelled section for the community side of the parish, in two single-layer cards side by side (stacked on a narrow screen), each with titled parts separated by a hairline and no card inside a card:
 * 1. Parish Calendar And Activities: the upcoming parish events, Your Parish This Week and the Feast Days And Holy Days Of Obligation;
 * 2. Parish Communication: the Announcements (one section: the Announcements page's own list, the single source) and the News & Updates.
 * Every part keeps its own source, right check and links (nothing is merged), shows its own loading, error and compact empty line, and is read only when the role's menu holds the page it comes from; a part the role may not read is left
 * out, a card with no part left is left out, and a part with no data stays visible with its link.
 */
export function DashboardParishLife() {
  //#region Hooks
  const eventsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.events)
  const calendarAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.parishCalendar)
  const liturgyAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.liturgy)
  const massAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.massRequests)
  const ministryAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.ministries)
  const announcementsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.announcements)
  const newsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.news)
  const liturgy = useDashboardLiturgy(liturgyAccess.canRead)
  /* A role with the Parish Calendar page but without the Events page reads the events from the parish calendar; Your Parish This Week and the Feast Days have no such fallback and are left out when their pages are not in the menu. */
  const calendar = useDashboardCalendar(calendarAccess.canRead)
  const news = useDashboardNews(newsAccess.canRead)
  const { today: todayIso } = useParishMoment()
  //#endregion

  //#region Render
  const calendarEntries = calendar.data ?? []
  const fromCalendar = { isLoading: calendar.isLoading, error: calendar.error }
  const lit = { isLoading: liturgy.isLoading, error: liturgy.error }

  const showEvents = eventsAccess.canRead || calendarAccess.canRead
  const showFeasts = liturgyAccess.canRead
  const showWeek = calendarAccess.canRead && massAccess.canRead && ministryAccess.canRead
  const showCalendarCard = showEvents || showWeek || showFeasts
  const showRightColumn = announcementsAccess.canRead || newsAccess.canRead
  if (!showCalendarCard && !showRightColumn) return null

  const newsItems: RowListItem[] = (news.data ?? []).map((item) => ({
    id: intToText(item.id),
    primary: item.title,
    secondary: joinFilled([usDate(item.newsDate), item.categoryName], ' · '),
    leading: <DateTile month={dateTileParts(item.newsDate).month} day={dateTileParts(item.newsDate).day} />,
    action: <CardLink id={`lnkDashboardNews${intToText(item.id)}`} to="/view-news" state={{ id: item.id }} description={`Read more about ${item.title}`}>Read More</CardLink>,
  }))

  return (
    <Stack as="section" id="sectionDashboardParishLife" aria-labelledby="hdgDashboardParishLife" gap={4}>
      <SectionHeading id="hdgDashboardParishLife" title="Parish Life" description="What is happening in our parish community." />
      <Grid cols={showCalendarCard && showRightColumn ? 'pair-lg' : 1} gap={5}>
        {showCalendarCard ? (
          <PortalCard id="cardDashboardParishCalendar" title="Parish Calendar And Activities" icon={<Icon as={CalendarDays} size="md" />}>
            {showEvents ? <DashboardUpcomingEvents calendar={calendarAccess.canRead ? { entries: calendarEvents(calendarEntries, todayIso, DASHBOARD_LIMITS.events), ...fromCalendar } : undefined} /> : null}
            {showWeek ? <DashboardParishWeek entries={calendarEntries} {...fromCalendar} /> : null}
            {showFeasts ? <DashboardCelebrations days={liturgy.data?.upcoming ?? []} {...lit} canOpenCalendar /> : null}
          </PortalCard>
        ) : null}
        {showRightColumn ? (
          <Stack gap={5}>
            <DashboardAnnouncements />
            {newsAccess.canRead ? (
              <DashboardFeedCard id="cardDashboardNews" title="News & Updates" viewAllPath={DASHBOARD_CONTENT_PATHS.news} isLoading={news.isLoading} error={news.error} items={newsItems} emptyText="No news to share right now." icon={<Icon as={MessageSquareText} size="md" />} />
            ) : null}
          </Stack>
        ) : null}
      </Grid>
    </Stack>
  )
  //#endregion
}
