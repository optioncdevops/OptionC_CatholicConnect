import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { clusterDashboardService } from '../services/clusterDashboardService'
import type { ClusterDashboardQuery } from '../types/ClusterDashboard.types'

/** Query keys of the Cluster Dashboard. */
export const clusterDashboardKeys = {
  all: ['cluster-dashboard'] as const,
  detail: (query: ClusterDashboardQuery) => ['cluster-dashboard', query] as const,
}

/** The dashboard for the filter; a new filter keeps the previous figures on screen while it reads. */
export const useClusterDashboard = (query: ClusterDashboardQuery) =>
  useQuery({ queryKey: clusterDashboardKeys.detail(query), queryFn: () => clusterDashboardService.get(query), select: (result) => result.data, placeholderData: keepPreviousData })

/**
 * Switches to another parish of the cluster: on success the new session replaces the old one and every cached answer is dropped, since each belonged to the parish
 * the user worked in before.
 */
export const useSwitchParish = () => {
  const queryClient = useQueryClient()
  const login = useSession((state) => state.login)
  return useMutation({
    mutationFn: (parishId: number) => clusterDashboardService.switchParish(parishId),
    onSuccess: (result) => {
      login(result.data.token, result.data.user, result.data.roles, result.data.menu)
      queryClient.clear()
    },
  })
}
