import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard. */
export const dashboardKeys = {
  counts: ['portal-dashboard'] as const,
  institutions: ['portal-dashboard', 'institutions'] as const,
}

/** The counts of the dashboard. */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.counts, queryFn: () => dashboardService.get(), select: (result) => result.data })

/** The counts of the Institutions tiles; asked for only when the account may read the Institutions menu (`enabled`). A refusal is not retried. */
export const useDashboardInstitutions = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.institutions, queryFn: () => dashboardService.institutions(), select: (result) => result.data, enabled, retry: false })
