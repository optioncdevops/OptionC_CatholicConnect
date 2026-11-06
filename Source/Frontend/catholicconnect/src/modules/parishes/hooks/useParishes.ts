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
}

export const useParishList = (query: PageQuery) =>
  useQuery({ queryKey: parishKeys.list(query), queryFn: () => parishService.list(query), placeholderData: keepPreviousData })

export const useParish = (id: string | undefined) =>
  useQuery({ queryKey: parishKeys.detail(id ?? ''), queryFn: () => parishService.get(id ?? ''), enabled: Boolean(id) })

export const useParishSummary = () => useQuery({ queryKey: parishKeys.summary, queryFn: () => parishService.summary() })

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
