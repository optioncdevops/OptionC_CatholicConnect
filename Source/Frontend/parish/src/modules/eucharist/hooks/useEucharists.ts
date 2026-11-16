import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { eucharistService } from '../services/eucharistService'
import type { EucharistInput, EucharistQuery, EucharistUpdateInput } from '../types/Eucharist.types'

/** Query keys of the Eucharist module: one place, so a mutation invalidates the lists and the entries. The list key holds the whole query. */
export const eucharistKeys = {
  all: ['eucharists'] as const,
  list: (query: EucharistQuery) => ['eucharists', 'list', query] as const,
  detail: (id: number) => ['eucharists', 'detail', id] as const,
  certificate: (id: number) => ['eucharists', 'certificate', id] as const,
  options: ['eucharists', 'options'] as const,
  members: (query: PageQuery) => ['eucharists', 'members', query] as const,
  member: (memberId: number) => ['eucharists', 'member', memberId] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the register; the previous rows stay on screen while the next page loads. */
export const useEucharists = (query: EucharistQuery) =>
  useQuery({ queryKey: eucharistKeys.list(query), queryFn: () => eucharistService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The entry of the edit form, read from the API every time the form opens (never from a cache). */
export const useEucharist = (id: number | undefined) =>
  useQuery({ queryKey: eucharistKeys.detail(id ?? 0), queryFn: () => eucharistService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The defaults of the form: read when the form opens and kept for a while. */
export const useEucharistOptions = () =>
  useQuery({ queryKey: eucharistKeys.options, queryFn: () => eucharistService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of the member picker; the previous results stay while the next search runs. */
export const useEucharistMemberSearch = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: eucharistKeys.members(query), queryFn: () => eucharistService.searchMembers(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The chosen member, read to prefill the form. */
export const useEucharistMember = (memberId: number | undefined) =>
  useQuery({ queryKey: eucharistKeys.member(memberId ?? 0), queryFn: () => eucharistService.member(memberId ?? 0), select: (result) => result.data, enabled: memberId !== undefined, gcTime: 0 })

/** The certificate data, read from the API every time the page opens. */
export const useEucharistCertificate = (id: number | undefined) =>
  useQuery({ queryKey: eucharistKeys.certificate(id ?? 0), queryFn: () => eucharistService.certificate(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateEucharist() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: EucharistInput): Promise<ApiResult<number>> => eucharistService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: eucharistKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateEucharist() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: EucharistUpdateInput): Promise<ApiResult<null>> => eucharistService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: eucharistKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteEucharist() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => eucharistService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: eucharistKeys.all }),
  })
}
