import { useQuery } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { dashboardService } from '../services/dashboardService'

/** The person and the seminary are in the key: another sign-in reads its own Dashboard. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  detail: (userId: string, seminaryId: number) => ['dashboard', userId, seminaryId] as const,
}

export function useDashboard() {
  const userId = useSession((state) => state.user?.id) ?? ''
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  return useQuery({ queryKey: dashboardKeys.detail(userId, seminaryId), queryFn: () => dashboardService.get(), select: (result) => result.data })
}
