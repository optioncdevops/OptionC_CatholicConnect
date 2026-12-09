import { Badge } from '@app/components/ui'
import type { RowListItem } from '@app/components/workspace'
import type { DashboardLiturgyDay } from '../../types/Dashboard.types'
import { usMonthDay } from '../../utils/dashboardContentUtils'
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
 * The next special days of the liturgy calendar in date order: the date and the special day of each row that carries one. The calendar holds no rank, colour or holy-day flag, so none is shown or
 * assumed; with none ahead it says so in one muted line. A holy day of obligation is not marked: the calendar carries no such flag.
 */
export function DashboardCelebrations({ days, isLoading, error, canOpenCalendar }: DashboardCelebrationsProps) {
  //#region Render
  const items: RowListItem[] = days.map((day) => ({
    id: String(day.id),
    primary: (day.dayOfSpecial ?? '').trim(),
    secondary: day.title,
    leading: <Badge tone="neutral">{usMonthDay(day.liturgyDate)}</Badge>,
  }))
  return (
    <DashboardBlock id="blockDashboardCelebrations" title="Upcoming Liturgical Celebrations" viewAllPath={canOpenCalendar ? DASHBOARD_CONTENT_PATHS.liturgy : undefined} viewAllLabel="View Calendar" isLoading={isLoading} error={error} items={items} emptyText="No feast days or special days ahead." />
  )
  //#endregion
}
