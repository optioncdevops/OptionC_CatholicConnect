import { useQuery } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { dashboardService } from '../services/dashboardService'

/** The person and the seminary are part of each key: "View As" and the seminary switch never show the other one's figures. */
export const dashboardKeys = {
  dashboard: (userId: string, seminaryId: number) => ['dashboard', userId, seminaryId] as const,
}

export function useDashboard() {
  const userId = useSession((state) => state.user?.id) ?? ''
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  return useQuery({ queryKey: dashboardKeys.dashboard(userId, seminaryId), queryFn: () => dashboardService.get(), select: (result) => result.data })
}
