import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { ministryService } from '../services/ministryService'
import type { MinistryInput, MinistryKind, MinistryQuery, MinistryUpdateInput } from '../types/Ministry.types'

/**
 * Query keys of the module, per page: one place, so a mutation invalidates the lists and the rows of its page. The list key holds the whole query; the keys of
 * the Groups reads of an office bearer (P64) carry `viaGroups`.
 */
export const ministryKeys = {
  all: (kind: MinistryKind) => ['ministries', kind] as const,
  list: (kind: MinistryKind, query: MinistryQuery) => ['ministries', kind, 'list', query] as const,
  detail: (kind: MinistryKind, id: number, viaGroups: boolean) => ['ministries', kind, 'detail', id, viaGroups] as const,
  options: (kind: MinistryKind, viaGroups: boolean) => ['ministries', kind, 'options', viaGroups] as const,
}

/** The query key of the Groups page (`modules/ministries/my-ministries`), refreshed after an office bearer's change. */
const GROUPS_KEY = ['my-ministries'] as const

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useMinistries = (kind: MinistryKind, query: MinistryQuery) =>
  useQuery({ queryKey: ministryKeys.list(kind, query), queryFn: () => ministryService.list(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The ministry of the edit form, read from the API every time the form opens (never from a cache). */
export const useMinistry = (kind: MinistryKind, id: number | undefined, viaGroups = false) =>
  useQuery({
    queryKey: ministryKeys.detail(kind, id ?? 0, viaGroups),
    queryFn: () => ministryService.get(kind, id ?? 0, viaGroups),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
  })

/** The lists of the member dialog: read when the form opens and kept. */
export const useMinistryOptions = (kind: MinistryKind, viaGroups = false) =>
  useQuery({ queryKey: ministryKeys.options(kind, viaGroups), queryFn: () => ministryService.options(kind, viaGroups), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists of the page refetch. */
export function useCreateMinistry(kind: MinistryKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MinistryInput): Promise<ApiResult<number>> => ministryService.create(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: ministryKeys.all(kind) }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists of the page and the Groups cards refetch. */
export function useUpdateMinistry(kind: MinistryKind, viaGroups = false) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MinistryUpdateInput): Promise<ApiResult<null>> => ministryService.update(kind, input, viaGroups),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: ministryKeys.all(kind) })
      void client.invalidateQueries({ queryKey: GROUPS_KEY })
    },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists of the page refetch. */
export function useDeleteMinistry(kind: MinistryKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => ministryService.remove(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: ministryKeys.all(kind) }),
  })
}
