import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard module. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
}

/** The figures of the dashboard of the signed-in user's parish. */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.all, queryFn: () => dashboardService.get(), select: (result) => result.data })
