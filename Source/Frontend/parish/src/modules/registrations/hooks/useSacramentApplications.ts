import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { sacramentApplicationService } from '../services/sacramentApplicationService'
import type { SacramentApplicationQuery, SacramentRequestDecisionInput } from '../types/Registration.types'

/** Query keys of the parish's sacrament applications: one place, so a decision refreshes the grid. The list key holds the whole query. */
export const sacramentApplicationKeys = {
  all: ['sacrament-applications-parish'] as const,
  list: (query: SacramentApplicationQuery) => ['sacrament-applications-parish', 'list', query] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useSacramentApplications = (query: SacramentApplicationQuery) =>
  useQuery({ queryKey: sacramentApplicationKeys.list(query), queryFn: () => sacramentApplicationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A decision answers with the `ApiResult` for the toast and refreshes the grid and the notifications (the head is told the decision in one). */
function useSacramentApplicationDecision(action: (input: SacramentRequestDecisionInput) => Promise<ApiResult<null>>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: action,
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: sacramentApplicationKeys.all })
      void client.invalidateQueries({ queryKey: ['notifications'] })
    },
  })
}

/** Approves an application. */
export const useApproveSacramentApplication = () => useSacramentApplicationDecision((input) => sacramentApplicationService.approve(input))

/** Rejects an application (the reason is required). */
export const useRejectSacramentApplication = () => useSacramentApplicationDecision((input) => sacramentApplicationService.reject(input))
