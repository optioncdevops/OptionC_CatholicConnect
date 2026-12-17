import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the Dashboard module. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  dashboard: ['dashboard', 'data'] as const,
  banner: (id: number) => ['dashboard', 'banner', id] as const,
  institutions: ['dashboard', 'institutions'] as const,
  clock: ['dashboard', 'clock'] as const,
}

/** The dashboard of the parish (the sections follow the role's rights on the server). */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.dashboard, queryFn: () => dashboardService.get(), select: (result) => result.data })

/** The image file of one banner; the tile turns it into an object URL. A banner never changes, so it is kept while the page lives. */
export const useDashboardBanner = (id: number) =>
  useQuery({ queryKey: dashboardKeys.banner(id), queryFn: () => dashboardService.banner(id), staleTime: Infinity, retry: false })

/** The counts of the Institutions card; asked for only when the role may read the Institution Report (`enabled`). A refusal is not retried. */
export const useDashboardInstitutions = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.institutions, queryFn: () => dashboardService.institutions(), select: (result) => result.data, enabled, retry: false })
