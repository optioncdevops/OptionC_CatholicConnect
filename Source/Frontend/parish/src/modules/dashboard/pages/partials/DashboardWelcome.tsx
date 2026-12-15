import { Row, Stack, Text } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { seasonToday } from '../../utils/dashboardContentUtils'
import { liturgicalPeriodOf, SEASON_NOTES } from '../../utils/liturgicalPeriod'
import { welcomeLine } from '../../utils/dashboardUtils'

interface DashboardWelcomeProps {
  parishName: string
  /** The signed-in user's full name from the session; the welcome stays neutral when blank. */
  userName?: string | null
}

/**
 * The welcome, the first row of the Spiritual Dashboard panel: today's date, the parish name as the page title in the application's sans-serif (24 px), one personal, spiritual welcome line and one slim line of
 * badges for the liturgical day (season and week, Sunday reading cycle, traditional season colour; from the shared rule-based calendar, no record read). The welcome is neutral on purpose (no time-of-day greeting)
 * while the Parish API sends no parish time zone to the browser. No band, no banner.
 */
export function DashboardWelcome({ parishName, userName }: DashboardWelcomeProps) {
  //#region Render
  const season = seasonToday()
  const period = liturgicalPeriodOf(new Date())
  const note = SEASON_NOTES[season.key]
  const inTriduum = period.triduum === 'goodFriday' || period.triduum === 'holySaturday'
  const seasonLabel = inTriduum ? 'Sacred Paschal Triduum' : period.weekLabel !== '' ? period.weekLabel : season.name
  const showColor = !inTriduum && period.triduum === ''
  return (
    <Stack as="header" gap={0}>
      <Text id="txtDashboardDate" size="xs" tone="muted" weight="semibold">{formatLongDate(todayIsoDate())}</Text>
      <Text as="h1" id="txtPageTitle" size="2xl" weight="bold">{parishName}</Text>
      <Text id="txtDashboardWelcome" tone="muted" size="md">{welcomeLine(userName)}</Text>
      <Row gap={2} wrap>
        <Badge tone={note.tone}>{seasonLabel}</Badge>
        <Badge tone="neutral">{period.yearLabel}</Badge>
        {showColor ? <Badge tone={note.tone} dot>{note.color}</Badge> : null}
      </Row>
    </Stack>
  )
  //#endregion
}
