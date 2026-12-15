import { Fragment, type ReactNode } from 'react'
import { Grid, Row, Stack } from '@app/components/layout'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { Card, CardLink, WidgetFrame } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useTheme } from '@app/stores/themeStore'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { useDashboardCalendar, useDashboardLiturgy } from '../../hooks/useDashboardContent'
import { calendarCelebrations, calendarEvents } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS, DASHBOARD_LIMITS } from '../../validators/Dashboard.validator'
import { DashboardAnnouncements } from './DashboardAnnouncements'
import { DashboardCelebrations } from './DashboardCelebrations'
import { DashboardParishWeek } from './DashboardParishWeek'
import { DashboardGospel } from './DashboardGospel'
import { DashboardPastorMessage } from './DashboardPastorMessage'
import { DashboardReadings } from './DashboardReadings'
import { DashboardUpcomingEvents } from './DashboardUpcomingEvents'

interface DashboardSpiritualProps {
  pastorName?: string | null
  /** The welcome (date, parish name, welcome line) drawn as the first row of the panel. */
  welcome?: ReactNode
}

/** The widget's accent, the application's primary colour in each theme (primary-700 and primary-300 of the theme): the widget's documented `accent` option takes a hex colour, not a CSS variable. */
const WIDGET_ACCENT = Object.freeze({ light: '#5a33a3', dark: '#b79bec' } as const)

/**
 * The Spiritual Dashboard, one panel of rows, the welcome (with the season line) first, then the Gospel:
 * 1. the welcome row passed by the page (date, parish, welcome line, season badges);
 * 2. **Today's Gospel from the Catholic Content widget** (`sections={['gospel']}`, full width; it needs only the build's widget script and key, no Liturgy Calendar right); a build without the widget falls back to the Acutis Gospel and readings for a role that may read them;
 * 3. Today's Mass Readings on the left (two thirds, the widget's compact layout: the list of references, not the full text) and the Saint of the Day above the Prayer of the Day on the right (one third, the card layout), three widget instances (shared script and request, each keeps the provider attribution);
 * 4. the upcoming liturgical celebrations of the Acutis calendar (the records carry no obligation status, so they are not called holy days, for a role that may read it) beside the upcoming parish events (for a role whose menu holds the Events page);
 * 5. the parish announcements beside Your Parish This Week (the next Mass, the next Mass intention, the user's ministries), each for a role whose menu holds its page;
 * 6. the Message from the Pastor at full width (for a role whose menu holds the Pastor Message page).
 * A part the role may see but that has no content shows one short muted line; a part the menu does not allow is not drawn, and no protected API is called for it.
 */
export function DashboardSpiritual({ pastorName, welcome }: DashboardSpiritualProps) {
  //#region Hooks
  const theme = useTheme((state) => state.mode)
  const pastorAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.pastorMessage)
  const liturgyAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.liturgy)
  const readingsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.dailyReadings)
  const eventsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.events)
  const calendarAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.parishCalendar)
  const announcementsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.announcements)
  const liturgy = useDashboardLiturgy(liturgyAccess.canRead)
  /* A role with the Parish Calendar page but without the Liturgy Calendar or the Events page (the Member) reads the feast days and the events from the parish calendar. */
  const calendar = useDashboardCalendar(calendarAccess.canRead)
  //#endregion

  //#region Render
  const today = liturgy.data?.today
  const todayIso = todayIsoDate()
  const lit = { isLoading: liturgy.isLoading, error: liturgy.error }
  const calendarEntries = calendar.data ?? []
  const fromCalendar = { isLoading: calendar.isLoading, error: calendar.error }
  const accent = theme === 'dark' ? WIDGET_ACCENT.dark : WIDGET_ACCENT.light

  /* The scripture row with the existing Daily Reading page link for a role whose menu holds it. */
  const dailyReadingLink = readingsAccess.canRead ? <Row justify="end"><CardLink id="lnkDashboardDailyReading" to={DASHBOARD_CONTENT_PATHS.dailyReadings} arrow>View Daily Reading</CardLink></Row> : null

  const rows: { key: string; node: ReactNode }[] = []
  if (welcome) rows.push({ key: 'welcome', node: welcome })

  /* Row 2, Today's Gospel, the feature of the page: the Catholic Content widget's `gospel` section at full width, as one card (the widget draws its own title and reference, so nothing is wrapped around it). A build without the widget falls back to the Acutis Gospel and readings for a role that may read the calendar. */
  if (catholicContentWidgetEnabled) {
    rows.push({ key: 'gospel', node: <WidgetFrame><CatholicContentWidget id="widgetGospelOfTheDay" sections={['gospel']} layout="card" headingLevel={2} showDate={false} showCredit={false} accent={accent} /></WidgetFrame> })
  } else if (liturgyAccess.canRead) {
    rows.push({ key: 'gospel', node: <Grid cols={2} gap={4}><DashboardGospel day={today} {...lit} /><Stack gap={2}><DashboardReadings day={today} {...lit} />{dailyReadingLink}</Stack></Grid> })
  } else if (readingsAccess.canRead) {
    rows.push({ key: 'gospel', node: dailyReadingLink })
  }

  /* Row 3, the rest of the day: the Mass readings, the Saint of the Day and the Prayer of the Day side by side (one script and one request; each box keeps the provider attribution). */
  if (catholicContentWidgetEnabled) {
    rows.push({
      key: 'daily',
      node: (
        <Stack gap={2}>
          <Grid cols="2-1" gap={4}>
            <WidgetFrame><CatholicContentWidget id="widgetReadingsOfTheDay" sections={['massreadings']} layout="compact" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
            <Stack gap={4}>
              <WidgetFrame><CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="card" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
              <WidgetFrame><CatholicContentWidget id="widgetPrayerOfTheDay" sections={['prayer']} layout="card" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
            </Stack>
          </Grid>
          {dailyReadingLink}
        </Stack>
      ),
    })
  }

  /* Row 4, the liturgical celebrations beside the upcoming parish events (one column when the role holds only one of the two). */
  if (liturgyAccess.canRead || eventsAccess.canRead || calendarAccess.canRead) {
    rows.push({
      key: 'celebrationsAndEvents',
      node: (
        <Grid cols={(liturgyAccess.canRead || calendarAccess.canRead) && (eventsAccess.canRead || calendarAccess.canRead) ? 2 : 1} gap={4}>
          {liturgyAccess.canRead
            ? <DashboardCelebrations days={liturgy.data?.upcoming ?? []} {...lit} canOpenCalendar />
            : calendarAccess.canRead ? <DashboardCelebrations days={calendarCelebrations(calendarEntries, todayIso, DASHBOARD_LIMITS.celebrations)} {...fromCalendar} canOpenCalendar /> : null}
          <DashboardUpcomingEvents calendar={calendarAccess.canRead ? { entries: calendarEvents(calendarEntries, todayIso, DASHBOARD_LIMITS.events), ...fromCalendar } : undefined} />
        </Grid>
      ),
    })
  }

  /* Row 5, the parish announcements beside Your Parish This Week (each for a role whose menu holds its page). */
  if (announcementsAccess.canRead || calendarAccess.canRead) {
    rows.push({
      key: 'announcements',
      node: (
        <Grid cols={announcementsAccess.canRead && calendarAccess.canRead ? 2 : 1} gap={4}>
          <DashboardAnnouncements />
          {calendarAccess.canRead ? <DashboardParishWeek entries={calendarEntries} {...fromCalendar} /> : null}
        </Grid>
      ),
    })
  }

  /* Row 6, the pastor's message at full width, the last block of the panel. */
  if (pastorAccess.canRead) rows.push({ key: 'pastoral', node: <DashboardPastorMessage pastorName={pastorName} /> })

  return (
    <Card id="cardDashboardSpiritual" title="Spiritual Dashboard" header="band">
      <Stack gap={5}>
        {rows.map((row) => (
          <Fragment key={row.key}>
            {row.node}
          </Fragment>
        ))}
      </Stack>
    </Card>
  )
  //#endregion
}
