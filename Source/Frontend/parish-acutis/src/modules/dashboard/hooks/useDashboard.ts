import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard. */
export const dashboardKeys = {
  institutionSummary: ['dashboard', 'institution-summary'] as const,
}

/** The institution figures of every diocese; read only when `enabled` (the role may read the Institutions page). */
export const useInstitutionSummary = (enabled: boolean) =>
  useQuery({ queryKey: dashboardKeys.institutionSummary, queryFn: () => dashboardService.institutionSummary(), select: (result) => result.data, enabled })
