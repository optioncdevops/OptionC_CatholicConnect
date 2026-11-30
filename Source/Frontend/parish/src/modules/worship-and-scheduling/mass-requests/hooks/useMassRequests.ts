import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { massRequestService } from '../services/massRequestService'
import type { MassRequestQuery } from '../types/MassRequest.types'

/** Query keys of the Mass Requests module: one place, so a change refreshes the list and the request. The list key holds the whole query. */
export const massRequestKeys = {
  all: ['mass-requests'] as const,
  list: (query: MassRequestQuery) => ['mass-requests', 'list', query] as const,
  detail: (id: number) => ['mass-requests', 'detail', id] as const,
  options: ['mass-requests', 'options'] as const,
  members: (query: PageQuery) => ['mass-requests', 'members', query] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the list; the previous rows stay on screen while the next page loads. */
export const useMassRequests = (query: MassRequestQuery) =>
  useQuery({ queryKey: massRequestKeys.list(query), queryFn: () => massRequestService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The request of the edit form, read from the API every time the form opens. */
export const useMassRequest = (id: number | undefined) =>
  useQuery({ queryKey: massRequestKeys.detail(id ?? 0), queryFn: () => massRequestService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The churches, the member view flag and the own member: read when the page opens and kept for a while. */
export const useMassRequestOptions = () =>
  useQuery({ queryKey: massRequestKeys.options, queryFn: () => massRequestService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of the member picker (staff only); the previous results stay while the next search runs. */
export const useMassRequestMemberSearch = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: massRequestKeys.members(query), queryFn: () => massRequestService.searchMembers(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** Every change answers with the `ApiResult` for the toast and refreshes the module's lists. */
function useMassRequestMutation<TInput, TResult>(action: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: action, onSuccess: () => client.invalidateQueries({ queryKey: massRequestKeys.all }) })
}

/** Adds a request (answers the new id). */
export const useCreateMassRequest = () => useMassRequestMutation(massRequestService.create)

/** Updates a request while it is Requested. */
export const useUpdateMassRequest = () => useMassRequestMutation(massRequestService.update)

/** Approves a request with the amount. */
export const useApproveMassRequest = () => useMassRequestMutation(massRequestService.approve)

/** Rejects a request with the reason. */
export const useRejectMassRequest = () => useMassRequestMutation(massRequestService.reject)

/** Deletes a request while it is Requested. */
export const useDeleteMassRequest = () => useMassRequestMutation(massRequestService.remove)
