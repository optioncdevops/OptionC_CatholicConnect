import { Fragment, type ReactNode } from 'react'
import { Grid, Row, Stack } from '@app/components/layout'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { Card, CardLink, WidgetFrame } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useTheme } from '@app/stores/themeStore'
import { useDashboardLiturgy } from '../../hooks/useDashboardContent'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardCelebrations } from './DashboardCelebrations'
import { DashboardGospel } from './DashboardGospel'
import { DashboardLiturgyToday } from './DashboardLiturgyToday'
import { DashboardPastorMessage } from './DashboardPastorMessage'
import { DashboardReadings } from './DashboardReadings'
import { DashboardReflection } from './DashboardReflection'

interface DashboardSpiritualProps {
  pastorName?: string | null
}

/** The widget's accent, the application's primary colour in each theme (primary-700 and primary-300 of the theme): the widget's documented `accent` option takes a hex colour, not a CSS variable. */
const WIDGET_ACCENT = Object.freeze({ light: '#5a33a3', dark: '#b79bec' } as const)

/**
 * The Spiritual Dashboard, one panel of five rows under hairlines, not a stack of cards:
 * 1. the liturgical overview (season, today's celebration when the Acutis calendar has one and the role may read it, the Liturgical Calendar link);
 * 2. the pastor's message alone (the reflection belongs with the devotions);
 * 3. daily scripture: **Today's Mass Readings from the Catholic Content widget** (`sections={['reading']}`; it needs only the build's widget script and key, no Liturgy Calendar right), beside the Acutis Gospel only when that separate
 *    source is available to the role, otherwise full width; a build without the widget falls back to the Acutis Gospel and readings for a role that may read them;
 * 4. the Saint of the Day and the Prayer of the Day (two widget instances; shared script and request, each keeps the provider attribution) and the Daily Reflection as one compact line (no verified source);
 * 5. the upcoming liturgical celebrations of the Acutis calendar (the records carry no obligation status, so they are not called holy days), for a role that may read it.
 * A part the role may see but that has no content shows one short muted line; a part the menu does not allow is not drawn, and no protected API is called for it.
 */
export function DashboardSpiritual({ pastorName }: DashboardSpiritualProps) {
  //#region Hooks
  const theme = useTheme((state) => state.mode)
  const pastorAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.pastorMessage)
  const liturgyAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.liturgy)
  const readingsAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.dailyReadings)
  const liturgy = useDashboardLiturgy(liturgyAccess.canRead)
  //#endregion

  //#region Render
  const today = liturgy.data?.today
  const calendar = { isLoading: liturgy.isLoading, error: liturgy.error }
  const accent = theme === 'dark' ? WIDGET_ACCENT.dark : WIDGET_ACCENT.light

  /* The scripture row with the existing Daily Reading page link for a role whose menu holds it. */
  const dailyReadingLink = readingsAccess.canRead ? <Row justify="end"><CardLink id="lnkDashboardDailyReading" to={DASHBOARD_CONTENT_PATHS.dailyReadings} arrow>View Daily Reading</CardLink></Row> : null
  const ScriptureRow = ({ children }: { children: ReactNode }) => <Stack gap={2}>{children}</Stack>

  const rows: { key: string; node: ReactNode }[] = [
    { key: 'overview', node: <DashboardLiturgyToday day={today} isLoading={liturgy.isLoading} error={liturgy.error} canOpenCalendar={liturgyAccess.canRead} /> },
  ]
  if (pastorAccess.canRead) rows.push({ key: 'pastoral', node: <DashboardPastorMessage pastorName={pastorName} /> })

  /* Row 3, daily scripture. The Gospel is the Gospel field of today's Acutis calendar row, drawn for every role that may read the calendar (with its own compact unavailable line when the row has none); the readings widget sits beside it, or takes the full width for a role without the calendar. The page cannot see what the sealed widget holds, so the Acutis readings are not mixed into it: they are one View Daily Reading link away. */
  const separateGospel = liturgyAccess.canRead
  if (catholicContentWidgetEnabled) {
    const readings = <WidgetFrame><CatholicContentWidget id="widgetReadingsOfTheDay" sections={['reading']} layout="compact" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
    const readingsWithLink = <Stack gap={1}>{readings}{dailyReadingLink}</Stack>
    rows.push({ key: 'scripture', node: <ScriptureRow>{separateGospel ? <Grid cols={2} gap={4}><DashboardGospel day={today} {...calendar} />{readingsWithLink}</Grid> : readingsWithLink}</ScriptureRow> })
  } else if (liturgyAccess.canRead) {
    rows.push({ key: 'scripture', node: <ScriptureRow><Grid cols={2} gap={4}><DashboardGospel day={today} {...calendar} /><Stack gap={2}><DashboardReadings day={today} {...calendar} />{dailyReadingLink}</Stack></Grid></ScriptureRow> })
  } else if (readingsAccess.canRead) {
    rows.push({ key: 'scripture', node: <ScriptureRow>{dailyReadingLink}</ScriptureRow> })
  }

  /* Row 4, daily devotions: saint, reflection, prayer. The reflection has no verified source, so it is one compact line and the saint and the prayer keep the two balanced columns. */
  rows.push({
    key: 'devotions',
    node: (
      <Stack gap={4}>
        {catholicContentWidgetEnabled ? (
          <Grid cols={2} gap={4}>
            <WidgetFrame><CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="compact" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
            <WidgetFrame><CatholicContentWidget id="widgetPrayerOfTheDay" sections={['prayer']} layout="compact" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
          </Grid>
        ) : null}
        <DashboardReflection />
      </Stack>
    ),
  })
  if (liturgyAccess.canRead) {
    rows.push({ key: 'celebrations', node: <DashboardCelebrations days={liturgy.data?.upcoming ?? []} {...calendar} canOpenCalendar /> })
  }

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
