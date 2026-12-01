import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { confirmationService } from '../services/confirmationService'
import type { ConfirmationInput, ConfirmationQuery, ConfirmationUpdateInput } from '../types/Confirmation.types'

/** Query keys of the Confirmation module: one place, so a mutation invalidates the lists and the entries. The list key holds the whole query. */
export const confirmationKeys = {
  all: ['confirmations'] as const,
  list: (query: ConfirmationQuery) => ['confirmations', 'list', query] as const,
  detail: (id: number) => ['confirmations', 'detail', id] as const,
  certificate: (id: number) => ['confirmations', 'certificate', id] as const,
  options: ['confirmations', 'options'] as const,
  members: (query: PageQuery) => ['confirmations', 'members', query] as const,
  member: (memberId: number) => ['confirmations', 'member', memberId] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the register; the previous rows stay on screen while the next page loads. */
export const useConfirmations = (query: ConfirmationQuery) =>
  useQuery({ queryKey: confirmationKeys.list(query), queryFn: () => confirmationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The entry of the edit form, read from the API every time the form opens (never from a cache). */
export const useConfirmation = (id: number | undefined) =>
  useQuery({ queryKey: confirmationKeys.detail(id ?? 0), queryFn: () => confirmationService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The defaults of the form: read when the form opens and kept for a while. */
export const useConfirmationOptions = () =>
  useQuery({ queryKey: confirmationKeys.options, queryFn: () => confirmationService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of the member picker; the previous results stay while the next search runs. */
export const useConfirmationMemberSearch = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: confirmationKeys.members(query), queryFn: () => confirmationService.searchMembers(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The chosen member, read to prefill the form. */
export const useConfirmationMember = (memberId: number | undefined) =>
  useQuery({ queryKey: confirmationKeys.member(memberId ?? 0), queryFn: () => confirmationService.member(memberId ?? 0), select: (result) => result.data, enabled: memberId !== undefined, gcTime: 0 })

/** The certificate data, read from the API every time the page opens. */
export const useConfirmationCertificate = (id: number | undefined) =>
  useQuery({ queryKey: confirmationKeys.certificate(id ?? 0), queryFn: () => confirmationService.certificate(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateConfirmation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ConfirmationInput): Promise<ApiResult<number>> => confirmationService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: confirmationKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateConfirmation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ConfirmationUpdateInput): Promise<ApiResult<null>> => confirmationService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: confirmationKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteConfirmation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => confirmationService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: confirmationKeys.all }),
  })
}
