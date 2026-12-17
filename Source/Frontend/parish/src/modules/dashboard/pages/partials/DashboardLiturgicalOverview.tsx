import { Text } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import { AdventWreath, SeasonPanel, type SeasonFact } from '@app/components/portal'
import { Church, Cross, Sparkles, Sun } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { CardLink } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { joinFilled } from '@app/utilities/valueConvert'
import { useDashboardCalendar } from '../../hooks/useDashboardContent'
import { useParishMoment } from '../../hooks/useParishMoment'
import { calendarDay, isHolyDayOfObligation, nextMass, seasonOf, whenText } from '../../utils/dashboardContentUtils'
import { liturgicalPeriodOf, SEASON_NOTES } from '../../utils/liturgicalPeriod'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'

/** The icon of each season other than Advent (which has its own wreath), from the application's icon set: the star for Christmas, the cross for Lent, the rising sun for Easter and the church for Ordinary Time. */
const SEASON_ICONS: Record<string, AppIconComponent> = { christmas: Sparkles, ordinary: Church, lent: Cross, easter: Sun }

/**
 * The Liturgical Overview as a compact, light theme-tinted card (`SeasonPanel`, no dark banner): the season, the week and a general description of the season, the Sunday cycle, the traditional color with a color dot, and a link to the
 * calendar page the role's menu holds (the Liturgy Calendar, else the Parish Calendar). The season, week, cycle and color all come from the shared rule-based calendar (`liturgicalPeriodOf`, `seasonOf`, `SEASON_NOTES`: no record read,
 * nothing typed in). Advent shows a wreath whose lit candles follow the week of Advent; the other seasons show one small icon straight on the tint. When the role holds the Parish Calendar page and a Mass is ahead, one line names the next Mass
 * (day and time, type and church, Holy Day Of Obligation on the fixed dates) with All Mass Times and Request A Mass for the roles whose menus hold those pages; with no Mass ahead or a failed request the line is absent.
 */
export function DashboardLiturgicalOverview() {
  //#region Hooks
  const liturgyAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.liturgy)
  const calendarAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.parishCalendar)
  const scheduleAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.massSchedule)
  const requestAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.massRequests)
  const calendar = useDashboardCalendar(calendarAccess.canRead)
  const { today, now } = useParishMoment()
  //#endregion

  //#region Render
  const season = seasonOf(today)
  const period = liturgicalPeriodOf(calendarDay(today))
  const note = SEASON_NOTES[season.key]
  const inTriduum = period.triduum === 'goodFriday' || period.triduum === 'holySaturday'
  const showColor = !inTriduum && period.triduum === ''
  const calendarPath = liturgyAccess.canRead ? DASHBOARD_CONTENT_PATHS.liturgy : calendarAccess.canRead ? DASHBOARD_CONTENT_PATHS.parishCalendar : undefined
  const mass = calendarAccess.canRead && !calendar.error ? nextMass(calendar.data ?? [], today, now) : undefined
  const SeasonIcon = SEASON_ICONS[season.key]

  const facts: SeasonFact[] = [{ id: 'txtDashboardLiturgicalCycle', text: period.yearLabel }]
  if (showColor) facts.push({ id: 'txtDashboardLiturgicalColor', text: `Liturgical Color: ${note.color}`, tone: note.tone })

  return (
    <SeasonPanel
      id="cardDashboardLiturgy"
      eyebrow="Liturgical Season"
      title={inTriduum ? 'Sacred Paschal Triduum' : season.name}
      subtitle={period.weekLabel === '' ? undefined : period.weekLabel}
      description={note.description}
      visual={season.key === 'advent' ? <AdventWreath week={Math.min(period.week, 4)} /> : SeasonIcon ? <Icon as={SeasonIcon} size="xl" /> : undefined}
      facts={facts}
      actions={calendarPath ? <CardLink id="lnkDashboardLiturgicalCalendar" to={calendarPath} arrow primary>View Liturgical Calendar</CardLink> : undefined}
      footnote={mass ? (
        <>
          <Text size="sm" weight="semibold" tone="primary">Next Mass</Text>
          <Text id="txtDashboardNextMass" size="sm" weight="medium">{joinFilled([whenText(mass.startDate, mass.startTime, today), mass.title, mass.groupName, mass.location, isHolyDayOfObligation(mass.startDate) ? 'Holy Day Of Obligation' : ''], ' · ')}</Text>
          {scheduleAccess.canRead ? <CardLink id="lnkDashboardAllMassTimes" to={DASHBOARD_CONTENT_PATHS.massSchedule} arrow primary>All Mass Times</CardLink> : null}
          {requestAccess.canRead ? <CardLink id="lnkDashboardRequestMass" to={DASHBOARD_CONTENT_PATHS.massRequests} arrow primary>Request A Mass</CardLink> : null}
        </>
      ) : undefined}
    />
  )
  //#endregion
}
