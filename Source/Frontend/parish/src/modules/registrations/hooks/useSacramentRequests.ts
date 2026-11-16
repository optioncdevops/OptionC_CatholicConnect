import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { sacramentRequestService } from '../services/sacramentRequestService'
import type { SacramentRequestDecisionInput, SacramentRequestInput, SacramentRequestKind, SacramentRequestQuery } from '../types/Registration.types'

/** Query keys of the register requests: one place, so a request or a decision refreshes the grid and the bell. The list key holds the whole query. */
export const sacramentRequestKeys = {
  all: ['sacrament-requests'] as const,
  list: (query: SacramentRequestQuery) => ['sacrament-requests', 'list', query] as const,
  mine: (query: SacramentRequestQuery) => ['sacrament-requests', 'mine', query] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useSacramentRequests = (query: SacramentRequestQuery) =>
  useQuery({ queryKey: sacramentRequestKeys.list(query), queryFn: () => sacramentRequestService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the signed-in user's own requests (My Requests); the previous rows stay on screen while the next page loads. */
export const useMySacramentRequests = (query: SacramentRequestQuery) =>
  useQuery({ queryKey: sacramentRequestKeys.mine(query), queryFn: () => sacramentRequestService.mine(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Every change answers with the `ApiResult` for the toast and refreshes the grid and the notifications (a request and a decision each send one). */
function useSacramentRequestMutation<TInput, TResult>(action: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: action,
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: sacramentRequestKeys.all })
      void client.invalidateQueries({ queryKey: ['notifications'] })
    },
  })
}

/** Sends a request about one register entry. */
export const useRequestSacramentEntry = () =>
  useSacramentRequestMutation(({ kind, input }: { kind: SacramentRequestKind; input: SacramentRequestInput }) => sacramentRequestService.request(kind, input))

/** Approves a request. */
export const useApproveSacramentRequest = () => useSacramentRequestMutation((input: SacramentRequestDecisionInput) => sacramentRequestService.approve(input))

/** Rejects a request. */
export const useRejectSacramentRequest = () => useSacramentRequestMutation((input: SacramentRequestDecisionInput) => sacramentRequestService.reject(input))
