import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { seminaryService } from '../services/seminaryService'
import type { SeminaryCreateInput, SeminaryInput } from '../types/Seminary.types'

/** Query keys of the seminary module: one place, so a mutation invalidates exactly what it changed. */
export const seminaryKeys = {
  all: ['seminaries'] as const,
  list: (query: PageQuery) => ['seminaries', 'list', query] as const,
  detail: (id: number) => ['seminaries', 'detail', id] as const,
  options: () => ['seminaries', 'options'] as const,
}

export const useSeminaryList = (query: PageQuery) =>
  useQuery({ queryKey: seminaryKeys.list(query), queryFn: () => seminaryService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useSeminary = (id: number | undefined) =>
  useQuery({ queryKey: seminaryKeys.detail(id ?? 0), queryFn: () => seminaryService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useSeminaryOptions = () =>
  useQuery({ queryKey: seminaryKeys.options(), queryFn: () => seminaryService.options(), select: (result) => result.data })

/** An add (with the first Administrator) or an update answers with the `ApiResult` for the page's toast. */
export function useSaveSeminary(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SeminaryCreateInput | SeminaryInput): Promise<ApiResult<number | null>> => (id ? seminaryService.update(id, input) : seminaryService.create(input as SeminaryCreateInput)),
    onSuccess: () => client.invalidateQueries({ queryKey: seminaryKeys.all }),
  })
}

export function useSetSeminaryStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, isActive }: { id: number; isActive: boolean }) => seminaryService.setStatus(id, isActive),
    onSuccess: () => client.invalidateQueries({ queryKey: seminaryKeys.all }),
  })
}
