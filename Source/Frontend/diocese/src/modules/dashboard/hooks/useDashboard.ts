import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard: one place. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
}

/** The dashboard of the diocese, read when the page opens. */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.all, queryFn: () => dashboardService.get(), select: (result) => result.data })
