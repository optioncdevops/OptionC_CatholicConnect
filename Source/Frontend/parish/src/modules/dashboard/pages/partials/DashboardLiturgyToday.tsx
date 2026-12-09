import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Skeleton } from '@app/components/ui'
import { CardLink, SubSection } from '@app/components/workspace'
import type { DashboardLiturgyDay } from '../../types/Dashboard.types'
import { seasonToday } from '../../utils/dashboardContentUtils'
import { liturgicalPeriodOf, SEASON_NOTES } from '../../utils/liturgicalPeriod'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'

interface DashboardLiturgyTodayProps {
  /** Today's row of the liturgy calendar, when the role may read it and the calendar has one. */
  day?: DashboardLiturgyDay
  isLoading: boolean
  error: unknown
  /** Whether the role's menu holds the Liturgy Calendar page (the API checks the same right). Without it no calendar data is requested. */
  canOpenCalendar: boolean
}

/**
 * The liturgical overview, one full-width line of the spiritual panel: the season (the shared rule-based calculation, its tone the only seasonal accent), today's celebration (the title of today's row of
 * the liturgy calendar, e.g. "Second Sunday of Advent", with its special day) and the Liturgical Calendar link. The season is never used as the celebration: when the calendar has no row for today or fails,
 * it says so in one line; a role without the calendar right sees the season only (the celebration needs the Acutis calendar, a protected parish record, and the Catholic Content widget exposes none to the page). The week of the season and the Sunday-cycle year are computed by the Roman Rite's general rule (`utils/liturgicalPeriod.ts`, built on the shared season function), not read from a record. The calendar table holds no rank, colour or holy-day field (`ParishAcutis.LiturgyReading`), so none is shown or inferred (nor is a colour or holy-day status).
 */
export function DashboardLiturgyToday({ day, isLoading, error, canOpenCalendar }: DashboardLiturgyTodayProps) {
  //#region Render
  const season = seasonToday()
  const period = liturgicalPeriodOf(new Date())
  const note = SEASON_NOTES[season.key]
  const inTriduum = period.triduum === 'goodFriday' || period.triduum === 'holySaturday'
  const seasonName = inTriduum ? 'Sacred Paschal Triduum' : season.name
  const description = inTriduum
    ? "The three days from the evening Mass of the Lord's Supper to Easter Sunday: the Passion, death and Resurrection of the Lord."
    : period.triduum === 'holyThursday'
      ? "Holy Thursday: the Sacred Paschal Triduum begins with the evening Mass of the Lord's Supper."
      : note.description
  const special = (day?.dayOfSpecial ?? '').trim()
  /* The fields share the width equally: the count of the fields drawn picks the column set (2 to 5). */
  const fields = 2 + (period.weekLabel !== '' ? 1 : 0) + (!inTriduum && period.triduum === '' ? 1 : 0) + (canOpenCalendar ? 1 : 0)
  const columns = fields >= 5 ? 5 : fields === 4 ? 4 : fields === 3 ? 3 : 2
  return (
    <SubSection id="blockDashboardLiturgyToday" title="Liturgical Overview" actions={canOpenCalendar ? <CardLink id="lnkDashboardLiturgyCalendar" to={DASHBOARD_CONTENT_PATHS.liturgy} arrow>Liturgical Calendar</CardLink> : undefined}>
    <Stack gap={2}>
    <Grid cols={columns} gap={4}>
        <Stack gap={1}>
          <Text tone="muted" size="xs" weight="semibold">Liturgical Season</Text>
          <Text id="txtDashboardSeason" size="md" weight="semibold">{seasonName}</Text>
        </Stack>
        <Show when={period.weekLabel !== ''}>
          <Stack gap={0}>
            <Text tone="muted" size="xs" weight="semibold">Liturgical Week</Text>
            <Text id="txtDashboardLiturgicalWeek" size="md" weight="semibold">{period.weekLabel}</Text>
          </Stack>
        </Show>
        <Stack gap={0}>
          <Text tone="muted" size="xs" weight="semibold">Sunday Reading Cycle</Text>
          <Text id="txtDashboardLiturgicalYear" size="md" weight="semibold">{period.yearLabel}</Text>
        </Stack>
        <Show when={!inTriduum && period.triduum === ''}>
          <Stack gap={0}>
            <Text tone="muted" size="xs" weight="semibold">Traditional Season Color</Text>
            <Row gap={2}><Badge tone={note.tone} dot>{note.color}</Badge></Row>
          </Stack>
        </Show>
        <Show when={canOpenCalendar}>
          <Stack gap={0}>
            <Text tone="muted" size="xs" weight="semibold">Today&apos;s Celebration</Text>
            {canOpenCalendar && isLoading ? <Skeleton height="md" /> : null}
            <Show when={canOpenCalendar && day}>
              <Text id="txtDashboardCelebration" size="md" weight="semibold">{day?.title}</Text>
            </Show>
            <Show when={canOpenCalendar && special !== ''}>
              <Text id="txtDashboardSpecialDay" tone="muted">{special}</Text>
            </Show>
            <Show when={canOpenCalendar && !isLoading && !day && !error}>
              <Text id="txtDashboardNoCelebration" tone="muted">The liturgy calendar has no entry for today.</Text>
            </Show>
            <Show when={canOpenCalendar && !isLoading && error}>
              <Text id="txtDashboardCelebrationError" tone="danger">{errorMessage(error)}</Text>
            </Show>
          </Stack>
        </Show>
    </Grid>
    <Text id="txtDashboardSeasonDescription" tone="muted">{description}</Text>
    </Stack>
    </SubSection>
  )
  //#endregion
}
