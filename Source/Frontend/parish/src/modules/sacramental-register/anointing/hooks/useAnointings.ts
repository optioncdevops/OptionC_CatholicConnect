import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { anointingService } from '../services/anointingService'
import type { AnointingInput, AnointingQuery, AnointingUpdateInput } from '../types/Anointing.types'

/** Query keys of the Anointing module: one place, so a mutation invalidates the lists and the entries. The list key holds the whole query. */
export const anointingKeys = {
  all: ['anointings'] as const,
  list: (query: AnointingQuery) => ['anointings', 'list', query] as const,
  detail: (id: number) => ['anointings', 'detail', id] as const,
  options: ['anointings', 'options'] as const,
  members: (query: PageQuery) => ['anointings', 'members', query] as const,
  member: (memberId: number) => ['anointings', 'member', memberId] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the register; the previous rows stay on screen while the next page loads. */
export const useAnointings = (query: AnointingQuery) =>
  useQuery({ queryKey: anointingKeys.list(query), queryFn: () => anointingService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The entry of the edit form, read from the API every time the form opens (never from a cache). */
export const useAnointing = (id: number | undefined) =>
  useQuery({ queryKey: anointingKeys.detail(id ?? 0), queryFn: () => anointingService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The defaults of the form: read when the form opens and kept for a while. */
export const useAnointingOptions = () =>
  useQuery({ queryKey: anointingKeys.options, queryFn: () => anointingService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of the member picker; the previous results stay while the next search runs. */
export const useAnointingMemberSearch = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: anointingKeys.members(query), queryFn: () => anointingService.searchMembers(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The chosen member, read to prefill the form. */
export const useAnointingMember = (memberId: number | undefined) =>
  useQuery({ queryKey: anointingKeys.member(memberId ?? 0), queryFn: () => anointingService.member(memberId ?? 0), select: (result) => result.data, enabled: memberId !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateAnointing() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AnointingInput): Promise<ApiResult<number>> => anointingService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: anointingKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateAnointing() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AnointingUpdateInput): Promise<ApiResult<null>> => anointingService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: anointingKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteAnointing() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => anointingService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: anointingKeys.all }),
  })
}
