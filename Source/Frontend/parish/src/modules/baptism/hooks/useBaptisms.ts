import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { baptismService } from '../services/baptismService'
import type { BaptismInput, BaptismQuery, BaptismUpdateInput } from '../types/Baptism.types'

/** Query keys of the Baptism module: one place, so a mutation invalidates the lists and the entries. The list key holds the whole query. */
export const baptismKeys = {
  all: ['baptisms'] as const,
  list: (query: BaptismQuery) => ['baptisms', 'list', query] as const,
  detail: (id: number) => ['baptisms', 'detail', id] as const,
  certificate: (id: number) => ['baptisms', 'certificate', id] as const,
  options: ['baptisms', 'options'] as const,
  members: (query: PageQuery) => ['baptisms', 'members', query] as const,
  member: (memberId: number) => ['baptisms', 'member', memberId] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the register; the previous rows stay on screen while the next page loads. */
export const useBaptisms = (query: BaptismQuery) =>
  useQuery({ queryKey: baptismKeys.list(query), queryFn: () => baptismService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The entry of the edit form, read from the API every time the form opens (never from a cache). */
export const useBaptism = (id: number | undefined) =>
  useQuery({ queryKey: baptismKeys.detail(id ?? 0), queryFn: () => baptismService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The defaults of the form: read when the form opens and kept for a while. */
export const useBaptismOptions = () =>
  useQuery({ queryKey: baptismKeys.options, queryFn: () => baptismService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of the member picker; the previous results stay while the next search runs. */
export const useBaptismMemberSearch = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: baptismKeys.members(query), queryFn: () => baptismService.searchMembers(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The chosen member, read to prefill the form. */
export const useBaptismMember = (memberId: number | undefined) =>
  useQuery({ queryKey: baptismKeys.member(memberId ?? 0), queryFn: () => baptismService.member(memberId ?? 0), select: (result) => result.data, enabled: memberId !== undefined, gcTime: 0 })

/** The certificate data, read from the API every time the page opens. */
export const useBaptismCertificate = (id: number | undefined) =>
  useQuery({ queryKey: baptismKeys.certificate(id ?? 0), queryFn: () => baptismService.certificate(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateBaptism() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: BaptismInput): Promise<ApiResult<number>> => baptismService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: baptismKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateBaptism() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: BaptismUpdateInput): Promise<ApiResult<null>> => baptismService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: baptismKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteBaptism() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => baptismService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: baptismKeys.all }),
  })
}
