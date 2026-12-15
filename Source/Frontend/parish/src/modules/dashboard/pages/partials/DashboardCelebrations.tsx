import { Badge, Icon } from '@app/components/ui'
import { DateTile } from '@app/components/portal'
import { Church } from '@app/components/icons/fontAwesome'
import type { RowListItem } from '@app/components/workspace'
import { joinFilled } from '@app/utilities/valueConvert'
import type { DashboardLiturgyDay } from '../../types/Dashboard.types'
import { dateTileParts, isHolyDayOfObligation, weekdayOf } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardBlock } from './DashboardBlock'

interface DashboardCelebrationsProps {
  days: readonly DashboardLiturgyDay[]
  /** The calendar request is still running. */
  isLoading: boolean
  /** The calendar request failed: the card shows the failure, never "no special days". */
  error: unknown
  /** Whether the role's menu holds the Liturgy Calendar page (View Calendar). */
  canOpenCalendar: boolean
}

/**
 * The next feast days in date order as a liturgical calendar card: a date tile, the special day, the weekday and the day's title of each row that carries one. The calendar holds no holy-day flag, so the Holy Day Of Obligation badge
 * comes from the fixed dates of the United States (`isHolyDayOfObligation`); the calendar carries no rank either, so no classification is shown. With none ahead the card says so in one friendly line.
 */
export function DashboardCelebrations({ days, isLoading, error, canOpenCalendar }: DashboardCelebrationsProps) {
  //#region Render
  const items: RowListItem[] = days.map((day) => {
    const tile = dateTileParts(day.liturgyDate)
    return {
      id: String(day.id),
      primary: (day.dayOfSpecial ?? '').trim(),
      secondary: joinFilled([weekdayOf(day.liturgyDate), day.title], ' · '),
      leading: <DateTile month={tile.month} day={tile.day} />,
      badge: isHolyDayOfObligation(day.liturgyDate) ? <Badge tone="gold">Holy Day Of Obligation</Badge> : undefined,
    }
  })
  return (
    <DashboardBlock id="blockDashboardCelebrations" title="Feast Days And Holy Days Of Obligation" viewAllPath={canOpenCalendar ? DASHBOARD_CONTENT_PATHS.liturgy : undefined} viewAllLabel="View Calendar" isLoading={isLoading} error={error} items={items} emptyText="No feast days or special days ahead." icon={<Icon as={Church} size="sm" />} />
  )
  //#endregion
}
