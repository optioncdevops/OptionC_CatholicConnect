import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { parishService } from '@app/services/parishService'
import type { ParishInput } from '@app/types/parish'

/** Query keys of the parish module: one place, so a mutation invalidates exactly what it changed. */
export const parishKeys = {
  all: ['parishes'] as const,
  list: (query: PageQuery) => ['parishes', 'list', query] as const,
  detail: (id: string) => ['parishes', 'detail', id] as const,
  summary: ['parishes', 'summary'] as const,
  options: ['parishes', 'options'] as const,
}

/** The queries give the pages the data; the API's message is only needed by a mutation, so a query unwraps `ApiResult.data`. */
export const useParishList = (query: PageQuery) =>
  useQuery({ queryKey: parishKeys.list(query), queryFn: () => parishService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useParish = (id: string | undefined) =>
  useQuery({ queryKey: parishKeys.detail(id ?? ''), queryFn: () => parishService.get(id ?? ''), select: (result) => result.data, enabled: Boolean(id) })

export const useParishSummary = () => useQuery({ queryKey: parishKeys.summary, queryFn: () => parishService.summary(), select: (result) => result.data })

export const useParishOptions = () => useQuery({ queryKey: parishKeys.options, queryFn: () => parishService.options(), select: (result) => result.data })

/** A save answers with the `ApiResult` (the saved parish and the API's message) for the page to show in a toast. */
export function useSaveParish(id?: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishInput) => (id ? parishService.update(id, input) : parishService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: parishKeys.all }),
  })
}

export function useDeleteParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => parishService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: parishKeys.all }),
  })
}
