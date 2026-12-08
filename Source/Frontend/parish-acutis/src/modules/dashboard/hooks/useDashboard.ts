import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard module. */
export const dashboardKeys = {
  summary: ['dashboard', 'summary'] as const,
  institutionSummary: ['dashboard', 'institution-summary'] as const,
}

/** The counts of the dashboard, read again every time the page opens (the figures change when a diocese or a parish is saved). */
export const useDashboardSummary = () =>
  useQuery({ queryKey: dashboardKeys.summary, queryFn: () => dashboardService.summary(), select: (result) => result.data, refetchOnMount: 'always' })

/** The institution figures of every diocese; read only when `enabled` (the role may read the Institutions page). */
export const useInstitutionSummary = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.institutionSummary, queryFn: () => dashboardService.institutionSummary(), select: (result) => result.data, enabled })
