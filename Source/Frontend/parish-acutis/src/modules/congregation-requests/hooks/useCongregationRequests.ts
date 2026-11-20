import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { congregationRequestService } from '../services/congregationRequestService'
import type { CongregationRequestApproval, CongregationRequestListQuery } from '../types/CongregationRequest.types'

/** Query keys of the request module. */
export const congregationRequestKeys = {
  all: ['congregation-requests'] as const,
  list: (query: CongregationRequestListQuery) => ['congregation-requests', 'list', query] as const,
  detail: (id: number) => ['congregation-requests', 'detail', id] as const,
  linkOptions: (congregationType: number, search: string) => ['congregation-requests', 'link', congregationType, search] as const,
}

export const useCongregationRequestList = (query: CongregationRequestListQuery) =>
  useQuery({ queryKey: congregationRequestKeys.list(query), queryFn: () => congregationRequestService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useCongregationRequest = (id: number | undefined) =>
  useQuery({ queryKey: congregationRequestKeys.detail(id ?? 0), queryFn: () => congregationRequestService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The Link To Existing picker: searched on the server by the (debounced) text the reviewer types. */
export const useLinkCongregationOptions = (congregationType: number, search: string, enabled: boolean) =>
  useQuery({ queryKey: congregationRequestKeys.linkOptions(congregationType, search), queryFn: () => congregationRequestService.linkOptions(congregationType, search), select: (result) => result.data, enabled: enabled && congregationType > 0, placeholderData: keepPreviousData })

/** An approval answers with the `ApiResult` for the page's toast; the request lists and the congregation master refetch. */
export function useApproveCongregationRequest(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (congregationId: number | null): Promise<ApiResult<CongregationRequestApproval>> => congregationRequestService.approve(id ?? 0, congregationId),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: congregationRequestKeys.all })
      await client.invalidateQueries({ queryKey: ['congregations'] })
    },
  })
}

export function useRejectCongregationRequest(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (reviewNote: string): Promise<ApiResult<null>> => congregationRequestService.reject(id ?? 0, reviewNote),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationRequestKeys.all }),
  })
}
