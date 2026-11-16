import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { baseCommunityService } from '../services/baseCommunityService'
import type { BaseCommunityInput, BaseCommunityMemberQuery, BaseCommunityQuery, BaseCommunityUpdateInput } from '../types/BaseCommunity.types'

/** Query keys of the Base Community module: one place, so a mutation invalidates the lists and the rows. The list keys hold the whole query. */
export const baseCommunityKeys = {
  all: ['base-communities'] as const,
  list: (query: BaseCommunityQuery) => ['base-communities', 'list', query] as const,
  detail: (id: number) => ['base-communities', 'detail', id] as const,
  families: (id: number) => ['base-communities', 'families', id] as const,
  members: (query: BaseCommunityMemberQuery) => ['base-communities', 'members', query] as const,
  presidents: (id: number) => ['base-communities', 'presidents', id] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useBaseCommunities = (query: BaseCommunityQuery) =>
  useQuery({ queryKey: baseCommunityKeys.list(query), queryFn: () => baseCommunityService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The community of the edit form, read from the API every time the form opens (never from a cache). */
export const useBaseCommunity = (id: number | undefined) =>
  useQuery({ queryKey: baseCommunityKeys.detail(id ?? 0), queryFn: () => baseCommunityService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The live families of a community. */
export const useBaseCommunityFamilies = (id: number) =>
  useQuery({ queryKey: baseCommunityKeys.families(id), queryFn: () => baseCommunityService.families(id), select: (result) => result.data })

/** One page of the members of a community; the previous rows stay on screen while the next page loads. */
export const useBaseCommunityMembers = (query: BaseCommunityMemberQuery) =>
  useQuery({ queryKey: baseCommunityKeys.members(query), queryFn: () => baseCommunityService.members(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The president choices of a community (edit only). */
export const useBaseCommunityPresidents = (id: number | undefined) =>
  useQuery({ queryKey: baseCommunityKeys.presidents(id ?? 0), queryFn: () => baseCommunityService.presidents(id ?? 0), select: (result) => result.data, enabled: id !== undefined })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateBaseCommunity() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: BaseCommunityInput): Promise<ApiResult<number>> => baseCommunityService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: baseCommunityKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateBaseCommunity() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: BaseCommunityUpdateInput): Promise<ApiResult<null>> => baseCommunityService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: baseCommunityKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteBaseCommunity() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => baseCommunityService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: baseCommunityKeys.all }),
  })
}
