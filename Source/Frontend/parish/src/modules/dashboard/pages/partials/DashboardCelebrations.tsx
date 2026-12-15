import { Badge } from '@app/components/ui'
import type { RowListItem } from '@app/components/workspace'
import { joinFilled } from '@app/utilities/valueConvert'
import type { DashboardLiturgyDay } from '../../types/Dashboard.types'
import { isHolyDayOfObligation, usMonthDay, weekdayOf } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardBlock } from './DashboardBlock'

interface DashboardCelebrationsProps {
  days: readonly DashboardLiturgyDay[]
  /** The calendar request is still running. */
  isLoading: boolean
  /** The calendar request failed: the block shows the failure, never "no special days". */
  error: unknown
  /** Whether the role's menu holds the Liturgy Calendar page (View Calendar). */
  canOpenCalendar: boolean
}

/**
 * The next feast days in date order: the date, the special day, the weekday and the day's title of each row that carries one. The calendar holds no holy-day flag, so the Holy Day Of Obligation badge
 * comes from the fixed dates of the United States (`isHolyDayOfObligation`); with none ahead the block says so in one muted line.
 */
export function DashboardCelebrations({ days, isLoading, error, canOpenCalendar }: DashboardCelebrationsProps) {
  //#region Render
  const items: RowListItem[] = days.map((day) => ({
    id: String(day.id),
    primary: (day.dayOfSpecial ?? '').trim(),
    secondary: joinFilled([weekdayOf(day.liturgyDate), day.title], ' · '),
    leading: <Badge tone="neutral">{usMonthDay(day.liturgyDate)}</Badge>,
    badge: isHolyDayOfObligation(day.liturgyDate) ? <Badge tone="gold">Holy Day Of Obligation</Badge> : undefined,
  }))
  return (
    <DashboardBlock id="blockDashboardCelebrations" title="Feast Days And Holy Days Of Obligation" viewAllPath={canOpenCalendar ? DASHBOARD_CONTENT_PATHS.liturgy : undefined} viewAllLabel="View Calendar" isLoading={isLoading} error={error} items={items} emptyText="No feast days or special days ahead." />
  )
  //#endregion
}
