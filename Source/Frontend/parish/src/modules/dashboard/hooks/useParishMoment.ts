import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'
import { parishMoment, type ParishMoment } from '../utils/parishClock'
import { dashboardKeys } from './useDashboard'

const TEN_MINUTES_MS = 10 * 60_000

/** Today and the time of day in the parish's time zone. Every dashboard block reads the same request, so they can never disagree about the day. */
export function useParishMoment(): ParishMoment {
  const clock = useQuery({ queryKey: dashboardKeys.clock, queryFn: () => dashboardService.clock(), select: (result) => result.data, staleTime: TEN_MINUTES_MS, retry: false })
  return parishMoment(clock.data, clock.dataUpdatedAt)
}
