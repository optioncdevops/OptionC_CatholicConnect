import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { matrimonyService } from '../services/matrimonyService'
import type { MatrimonyInput, MatrimonyQuery, MatrimonyUpdateInput } from '../types/Matrimony.types'

/** Query keys of the Matrimony module: one place, so a mutation invalidates the lists and the entries. The list key holds the whole query. */
export const matrimonyKeys = {
  all: ['matrimonies'] as const,
  list: (query: MatrimonyQuery) => ['matrimonies', 'list', query] as const,
  detail: (id: number) => ['matrimonies', 'detail', id] as const,
  certificate: (id: number) => ['matrimonies', 'certificate', id] as const,
  options: ['matrimonies', 'options'] as const,
  members: (query: PageQuery) => ['matrimonies', 'members', query] as const,
  member: (memberId: number) => ['matrimonies', 'member', memberId] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the register; the previous rows stay on screen while the next page loads. */
export const useMatrimonies = (query: MatrimonyQuery) =>
  useQuery({ queryKey: matrimonyKeys.list(query), queryFn: () => matrimonyService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The entry of the edit form, read from the API every time the form opens (never from a cache). */
export const useMatrimony = (id: number | undefined) =>
  useQuery({ queryKey: matrimonyKeys.detail(id ?? 0), queryFn: () => matrimonyService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The defaults of the form: read when the form opens and kept for a while. */
export const useMatrimonyOptions = () =>
  useQuery({ queryKey: matrimonyKeys.options, queryFn: () => matrimonyService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of a member picker of the form; the previous results stay while the next search runs. */
export const useMatrimonyMemberSearch = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: matrimonyKeys.members(query), queryFn: () => matrimonyService.searchMembers(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The member chosen as groom or bride, read to prefill that side of the form. */
export const useMatrimonyMember = (memberId: number | undefined) =>
  useQuery({ queryKey: matrimonyKeys.member(memberId ?? 0), queryFn: () => matrimonyService.member(memberId ?? 0), select: (result) => result.data, enabled: memberId !== undefined, gcTime: 0 })

/** The certificate data, read from the API every time the page opens. */
export const useMatrimonyCertificate = (id: number | undefined) =>
  useQuery({ queryKey: matrimonyKeys.certificate(id ?? 0), queryFn: () => matrimonyService.certificate(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateMatrimony() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MatrimonyInput): Promise<ApiResult<number>> => matrimonyService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: matrimonyKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateMatrimony() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MatrimonyUpdateInput): Promise<ApiResult<null>> => matrimonyService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: matrimonyKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteMatrimony() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => matrimonyService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: matrimonyKeys.all }),
  })
}
