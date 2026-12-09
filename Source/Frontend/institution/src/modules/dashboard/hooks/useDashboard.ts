import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard module. */
export const dashboardKeys = {
  session: ['dashboard', 'session'] as const,
  counts: ['dashboard', 'counts'] as const,
  compliance: ['dashboard', 'compliance'] as const,
}

/** The session of the signed-in user (`Authentication/GetSession`): the institution and the role shown on the welcome card. */
export const useInstitutionSession = () =>
  useQuery({ queryKey: dashboardKeys.session, queryFn: () => dashboardService.session(), select: (result) => result.data })

/** The counts of the dashboard; asked only when the signed-in account has the Dashboard right (a Staff account without it sees the welcome part only). */
export const useDashboardCounts = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.counts, queryFn: () => dashboardService.counts(), select: (result) => result.data, enabled })

/** The Compliance Renewals card; asked only when the signed-in account has the Compliance Renewals right. */
export const useDashboardCompliance = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.compliance, queryFn: () => dashboardService.compliance(), select: (result) => result.data, enabled })
