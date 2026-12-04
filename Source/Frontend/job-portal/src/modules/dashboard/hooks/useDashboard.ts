import { useQuery } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard. The token is part of the key, so a chosen account reads its own data. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  account: (token: string | null) => [...dashboardKeys.all, 'account', token] as const,
}

/** The signed-in account (role and place). */
export const useDashboardAccount = () => {
  const token = useSession((state) => state.token)
  return useQuery({ queryKey: dashboardKeys.account(token), queryFn: dashboardService.account, select: (result) => result.data, enabled: token !== null })
}
