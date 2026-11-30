import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { congregationUserService } from '../services/congregationUserService'
import { congregationKeys } from './useCongregations'
import type { CongregationUserCreateInput, CongregationUserListQuery, CongregationUserSummary, CongregationUserUpdateInput } from '../types/CongregationUser.types'

/** Query keys of the Users tab. A change to an account invalidates every congregation query (`['congregations']`), not only the tab: an active account keeps
 * its congregation and province from being deleted (scripts 480, 481), so the `inUse` flags of the master list and of the Provinces tab change with it. */
export const congregationUserKeys = {
  all: ['congregations', 'users'] as const,
  list: (query: CongregationUserListQuery) => ['congregations', 'users', 'list', query] as const,
}

export const useCongregationUserList = (query: CongregationUserListQuery) =>
  useQuery({ queryKey: congregationUserKeys.list(query), queryFn: () => congregationUserService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled: query.congregationId > 0 })

/** Every account of the congregation that matches the current search and sort, for the export of the whole filtered list. */
export const loadAllCongregationUsers = (query: CongregationUserListQuery): Promise<CongregationUserSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await congregationUserService.list({ ...query, pageNumber, pageSize })).data)

/** Adds a Provincial (no `id`) or updates an account (`id`). */
export function useSaveCongregationUser(congregationId: number, id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationUserCreateInput & CongregationUserUpdateInput): Promise<ApiResult<number | null>> => (id ? congregationUserService.update(congregationId, id, input) : congregationUserService.create(congregationId, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all }),
  })
}

export function useDeactivateCongregationUser(congregationId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationUserService.deactivate(congregationId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all }),
  })
}

export function useResetCongregationUserPassword(congregationId: number) {
  return useMutation({
    mutationFn: ({ id, newPassword, confirmPassword }: { id: number; newPassword: string; confirmPassword: string }) => congregationUserService.resetPassword(congregationId, id, newPassword, confirmPassword),
  })
}
