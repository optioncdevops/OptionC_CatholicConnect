import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '../services/dashboardService'

/** The query keys of the dashboard. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  session: () => [...dashboardKeys.all, 'session'] as const,
}

/** The session read fresh from the API each time the dashboard opens (menu and rights may have changed since the sign-in). */
export const useSessionRefresh = () =>
  useQuery({ queryKey: dashboardKeys.session(), queryFn: dashboardService.session, select: (result) => result.data, staleTime: 0, refetchOnMount: 'always' })
