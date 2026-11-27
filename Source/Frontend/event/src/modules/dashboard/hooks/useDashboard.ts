import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { dashboardService } from '../services/dashboardService'
import type { DashboardFilter } from '../types/Dashboard.types'

/** Query keys of the dashboard module. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  figures: (filter: DashboardFilter) => ['dashboard', 'figures', filter] as const,
}

/** The figures of the dashboard of the signed-in user's parish; the previous figures stay while another month loads. */
export const useDashboard = (filter: DashboardFilter) =>
  useQuery({ queryKey: dashboardKeys.figures(filter), queryFn: () => dashboardService.get(filter), select: (result) => result.data, placeholderData: keepPreviousData })

/** The Complete button of a task of the dashboard widget: answers with the `ApiResult` for the page's toast, then the dashboard refetches. */
export function useCompleteDashboardTask() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => dashboardService.completeTask(eventId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: dashboardKeys.all }),
  })
}
