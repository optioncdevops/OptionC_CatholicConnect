import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { funeralService } from '../services/funeralService'
import type { FuneralInput, FuneralQuery, FuneralUpdateInput } from '../types/Funeral.types'

/** Query keys of the Funeral module: one place, so a mutation invalidates the lists and the entries. The list key holds the whole query. */
export const funeralKeys = {
  all: ['funerals'] as const,
  list: (query: FuneralQuery) => ['funerals', 'list', query] as const,
  detail: (id: number) => ['funerals', 'detail', id] as const,
  certificate: (id: number) => ['funerals', 'certificate', id] as const,
  options: ['funerals', 'options'] as const,
  members: (query: PageQuery) => ['funerals', 'members', query] as const,
  member: (memberId: number) => ['funerals', 'member', memberId] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the register; the previous rows stay on screen while the next page loads. */
export const useFunerals = (query: FuneralQuery) =>
  useQuery({ queryKey: funeralKeys.list(query), queryFn: () => funeralService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The entry of the edit form, read from the API every time the form opens (never from a cache). */
export const useFuneral = (id: number | undefined) =>
  useQuery({ queryKey: funeralKeys.detail(id ?? 0), queryFn: () => funeralService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The defaults of the form: read when the form opens and kept for a while. */
export const useFuneralOptions = () =>
  useQuery({ queryKey: funeralKeys.options, queryFn: () => funeralService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of the member picker; the previous results stay while the next search runs. */
export const useFuneralMemberSearch = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: funeralKeys.members(query), queryFn: () => funeralService.searchMembers(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The chosen member, read to prefill the form. */
export const useFuneralMember = (memberId: number | undefined) =>
  useQuery({ queryKey: funeralKeys.member(memberId ?? 0), queryFn: () => funeralService.member(memberId ?? 0), select: (result) => result.data, enabled: memberId !== undefined, gcTime: 0 })

/** The certificate data, read from the API every time the page opens. */
export const useFuneralCertificate = (id: number | undefined) =>
  useQuery({ queryKey: funeralKeys.certificate(id ?? 0), queryFn: () => funeralService.certificate(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateFuneral() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FuneralInput): Promise<ApiResult<number>> => funeralService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: funeralKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateFuneral() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FuneralUpdateInput): Promise<ApiResult<null>> => funeralService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: funeralKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteFuneral() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => funeralService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: funeralKeys.all }),
  })
}
