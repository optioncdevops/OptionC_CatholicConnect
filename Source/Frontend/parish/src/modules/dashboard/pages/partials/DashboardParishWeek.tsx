import { Badge, Icon } from '@app/components/ui'
import { CalendarClock, Users } from '@app/components/icons/fontAwesome'
import { DateTile, IconTile } from '@app/components/portal'
import type { RowListItem } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { joinFilled } from '@app/utilities/valueConvert'
import { useDashboardMinistries, useDashboardNextMassRequest } from '../../hooks/useDashboardContent'
import { useParishMoment } from '../../hooks/useParishMoment'
import type { DashboardCalendarEntry } from '../../types/Dashboard.types'
import { dateTileParts, isHolyDayOfObligation, nextMass, whenText } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardBlock } from './DashboardBlock'

interface DashboardParishWeekProps {
  /** The dated entries of the parish calendar (the masses are among them); empty for a role without the Parish Calendar page. */
  entries: readonly DashboardCalendarEntry[]
  /** The calendar request is still running. */
  isLoading: boolean
  error: unknown
}

/**
 * Your Parish This Week, the parishioner's own few lines, each shown only when the role's menu holds the page it comes from (no protected request is made otherwise): the next Mass from the
 * parish calendar (with Holy Day Of Obligation on the fixed dates), the next approved Mass intention the user asked for (a parishioner sees the own requests only), and the user's own
 * ministries with the roles held. A line with nothing to show is left out; a class schedule for the children is not offered because no such data is kept.
 */
export function DashboardParishWeek({ entries, isLoading, error }: DashboardParishWeekProps) {
  //#region Hooks
  const calendarAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.parishCalendar)
  const massAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.massRequests)
  const ministryAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.ministries)
  const request = useDashboardNextMassRequest(massAccess.canRead)
  const ministries = useDashboardMinistries(ministryAccess.canRead)
  const { today, now } = useParishMoment()
  //#endregion

  //#region Render
  const items: RowListItem[] = []

  const mass = calendarAccess.canRead ? nextMass(entries, today, now) : undefined
  if (mass) {
    items.push({
      id: 'nextMass',
      leading: <DateTile month={dateTileParts(mass.startDate).month} day={dateTileParts(mass.startDate).day} />,
      primary: 'Your Next Mass',
      secondary: joinFilled([whenText(mass.startDate, mass.startTime, today), mass.groupName], ' · '),
      badge: isHolyDayOfObligation(mass.startDate) ? <Badge tone="gold">Holy Day Of Obligation</Badge> : undefined,
    })
  }

  const intention = request.data
  if (intention) {
    const dedicated = (intention.dedicatedTo ?? '').trim()
    items.push({
      id: 'massIntention',
      leading: <DateTile month={dateTileParts(intention.firstChoiceDate).month} day={dateTileParts(intention.firstChoiceDate).day} />,
      primary: 'Mass Intention',
      secondary: joinFilled([whenText(intention.firstChoiceDate, null, today), dedicated === '' ? intention.intention : `† ${dedicated}`, `requested by ${intention.requesterName}`], ' · '),
    })
  }

  const myMinistries = ministries.data ?? []
  if (myMinistries.length > 0) {
    items.push({
      id: 'ministry',
      leading: <IconTile><Icon as={Users} size="md" /></IconTile>,
      primary: 'Your Ministry',
      secondary: myMinistries.map((ministry) => joinFilled([ministry.name, ministry.myRoles], ' · ')).join(', '),
    })
  }

  const loading = isLoading || request.isLoading || ministries.isLoading
  return <DashboardBlock id="blockDashboardParishWeek" title="Your Parish This Week" isLoading={loading} error={error} items={items} emptyText="No parish activities scheduled this week." icon={<Icon as={CalendarClock} size="sm" />} />
  //#endregion
}
