import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard. */
export const dashboardKeys = {
  counts: ['portal-dashboard'] as const,
}

/** The counts of the dashboard. */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.counts, queryFn: () => dashboardService.get(), select: (result) => result.data })
