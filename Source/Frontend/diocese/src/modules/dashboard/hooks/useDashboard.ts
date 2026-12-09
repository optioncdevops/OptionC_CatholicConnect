import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'
import { toDashboardSchools } from '../utils/dashboardUtils'

/** Query keys of the dashboard: one place. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  zone: ['dashboard', 'time-zone'] as const,
  schools: ['dashboard', 'schools'] as const,
  institutions: ['dashboard', 'institutions'] as const,
}

/** The dashboard of the diocese, read when the page opens. */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.all, queryFn: () => dashboardService.get(), select: (result) => result.data })

/** The school figures of the legacy school system; asked for only when the role may see the Catholic Schools (`enabled`). A refusal is not retried. */
export const useDashboardSchools = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.schools, queryFn: () => dashboardService.schools(), select: (result) => toDashboardSchools(result.data), enabled, retry: false })

/** The time zone of the diocese for the date of the Bishop's Message; asked for only when the role may read that page (`enabled`). A refusal is not retried and the date then follows the browser. */
export const useDashboardTimeZone = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.zone, queryFn: () => dashboardService.bishopMessageZone(), select: (result) => result.data.timeZoneId, enabled, retry: false })

/** The counts of the Institutions card; asked for only when the role may read the Institution Report (`enabled`). A refusal is not retried. */
export const useDashboardInstitutions = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.institutions, queryFn: () => dashboardService.institutions(), select: (result) => result.data, enabled, retry: false })
