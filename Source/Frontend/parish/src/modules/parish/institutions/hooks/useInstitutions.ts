import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { institutionService } from '../services/institutionService'
import type { InstitutionInput, InstitutionQuery, InstitutionUpdateInput } from '../types/Institution.types'

/** Query keys of the Institutions module: one place, so a mutation invalidates the lists and the rows. The list key holds the whole query. */
export const institutionKeys = {
  all: ['institutions'] as const,
  list: (query: InstitutionQuery) => ['institutions', 'list', query] as const,
  detail: (id: number) => ['institutions', 'detail', id] as const,
  options: ['institutions', 'options'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useInstitutions = (query: InstitutionQuery) =>
  useQuery({ queryKey: institutionKeys.list(query), queryFn: () => institutionService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The institution of the edit form, read from the API every time the form opens (never from a cache). */
export const useInstitution = (id: number | undefined) =>
  useQuery({ queryKey: institutionKeys.detail(id ?? 0), queryFn: () => institutionService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The lists of the form and of the office bearer dialog: read when the form opens and kept. */
export const useInstitutionOptions = () =>
  useQuery({ queryKey: institutionKeys.options, queryFn: () => institutionService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateInstitution() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionInput): Promise<ApiResult<number>> => institutionService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateInstitution() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionUpdateInput): Promise<ApiResult<null>> => institutionService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteInstitution() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => institutionService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}
