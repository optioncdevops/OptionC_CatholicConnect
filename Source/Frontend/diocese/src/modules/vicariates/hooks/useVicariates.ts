import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { vicariateService } from '@app/services/vicariateService'
import type { VicariateInput } from '@app/types/vicariate'

/** Query keys of the vicariate module: one place, so a mutation invalidates exactly what it changed. */
export const vicariateKeys = {
  all: ['vicariates'] as const,
  list: (query: PageQuery) => ['vicariates', 'list', query] as const,
  detail: (id: number) => ['vicariates', 'detail', id] as const,
  options: ['vicariates', 'options'] as const,
}

export const useVicariateList = (query: PageQuery) =>
  useQuery({ queryKey: vicariateKeys.list(query), queryFn: () => vicariateService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useVicariate = (id: number | undefined) =>
  useQuery({ queryKey: vicariateKeys.detail(id ?? 0), queryFn: () => vicariateService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useVicariateOptions = () => useQuery({ queryKey: vicariateKeys.options, queryFn: () => vicariateService.options(), select: (result) => result.data })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveVicariate(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: VicariateInput): Promise<ApiResult<number | null>> => (id ? vicariateService.update(id, input) : vicariateService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: vicariateKeys.all }),
  })
}

export function useDeleteVicariate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => vicariateService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: vicariateKeys.all }),
  })
}
