import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'
import { toDashboardSchools } from '../utils/dashboardUtils'

/** Query keys of the dashboard: one place. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  schools: ['dashboard', 'schools'] as const,
}

/** The dashboard of the diocese, read when the page opens. */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.all, queryFn: () => dashboardService.get(), select: (result) => result.data })

/** The school figures of the legacy school system; asked for only when the role may see the Catholic Schools (`enabled`). A refusal is not retried. */
export const useDashboardSchools = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.schools, queryFn: () => dashboardService.schools(), select: (result) => toDashboardSchools(result.data), enabled, retry: false })
