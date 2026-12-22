import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { prayerRequestService } from '../services/prayerRequestService'
import type { PrayerChainMemberInput, PrayerChainQuery, PrayerMemberQuery, PrayerRequestMassIntentionInput, PrayerRequestQuery, PrayerRequestStatusInput } from '../types/PrayerRequest.types'

/** Query keys of the Prayer Requests module; a list key holds the whole query. */
export const prayerRequestKeys = {
  all: ['prayer-requests'] as const,
  list: (query: PrayerRequestQuery) => ['prayer-requests', 'list', query] as const,
  detail: (id: number) => ['prayer-requests', 'detail', id] as const,
  chain: (query: PrayerChainQuery) => ['prayer-requests', 'chain', query] as const,
  members: (query: PrayerMemberQuery) => ['prayer-requests', 'members', query] as const,
}

/** One page of the requests; the previous rows stay on screen while the next page loads (not asked when `enabled` is false). */
export const usePrayerRequests = (query: PrayerRequestQuery, enabled = true) =>
  useQuery({ queryKey: prayerRequestKeys.list(query), queryFn: () => prayerRequestService.list(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** One request, read every time the details dialog opens. */
export const usePrayerRequest = (id: number | undefined) =>
  useQuery({ queryKey: prayerRequestKeys.detail(id ?? 0), queryFn: () => prayerRequestService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** One page of the prayer chain members. */
export const usePrayerChainMembers = (query: PrayerChainQuery) =>
  useQuery({ queryKey: prayerRequestKeys.chain(query), queryFn: () => prayerRequestService.chain(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The members the picker offers for the text typed so far; read only while the dialog is open. */
export const usePrayerMemberOptions = (query: PrayerMemberQuery, enabled: boolean) =>
  useQuery({ queryKey: prayerRequestKeys.members(query), queryFn: () => prayerRequestService.searchMembers(query), select: (result) => result.data.items, enabled, placeholderData: keepPreviousData })

export function useUpdatePrayerRequestStatus() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: PrayerRequestStatusInput): Promise<ApiResult<null>> => prayerRequestService.updateStatus(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerRequestKeys.all }) })
}

export function useSetPrayerRequestMassIntention() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: PrayerRequestMassIntentionInput): Promise<ApiResult<null>> => prayerRequestService.setMassIntention(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerRequestKeys.all }) })
}

export function useDeletePrayerRequest() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerRequestService.remove(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerRequestKeys.all }) })
}

export function useAddPrayerChainMember() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: PrayerChainMemberInput): Promise<ApiResult<number>> => prayerRequestService.addChainMember(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerRequestKeys.all }) })
}

export function useRemovePrayerChainMember() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerRequestService.removeChainMember(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerRequestKeys.all }) })
}
