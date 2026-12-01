import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard module. */
export const dashboardKeys = {
  summary: ['dashboard', 'summary'] as const,
}

/** The counts of the dashboard, read again every time the page opens (the figures change when a diocese or a parish is saved). */
export const useDashboardSummary = () =>
  useQuery({ queryKey: dashboardKeys.summary, queryFn: () => dashboardService.summary(), select: (result) => result.data, refetchOnMount: 'always' })
