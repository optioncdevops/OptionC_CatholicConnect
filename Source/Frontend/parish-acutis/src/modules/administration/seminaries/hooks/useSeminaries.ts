import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { seminaryService } from '../services/seminaryService'
import type { SeminaryCreateInput, SeminaryInput, SeminaryListQuery, SeminarySummary, SeminaryTransferInput } from '../types/Seminary.types'

/** Query keys of the seminary module: one place, so a mutation invalidates exactly what it changed. */
export const seminaryKeys = {
  all: ['seminaries'] as const,
  list: (query: SeminaryListQuery) => ['seminaries', 'list', query] as const,
  detail: (id: number) => ['seminaries', 'detail', id] as const,
  options: ['seminaries', 'options'] as const,
}

export const useSeminaryList = (query: SeminaryListQuery) =>
  useQuery({ queryKey: seminaryKeys.list(query), queryFn: () => seminaryService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useSeminary = (id: number | undefined) =>
  useQuery({ queryKey: seminaryKeys.detail(id ?? 0), queryFn: () => seminaryService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useSeminaryOptions = (enabled = true) =>
  useQuery({ queryKey: seminaryKeys.options, queryFn: () => seminaryService.options(), select: (result) => result.data, enabled })

/** Every seminary that matches the current search, sort and filters, for the export of the whole filtered list. */
export const loadAllSeminaries = (query: SeminaryListQuery): Promise<SeminarySummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await seminaryService.list({ ...query, pageNumber, pageSize })).data)

/** An add (with the owner and the first Administrator) or an update answers with the `ApiResult` for the page's toast. */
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
    onSettled: () => client.invalidateQueries({ queryKey: seminaryKeys.all }),
  })
}

export function useTransferSeminary() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SeminaryTransferInput) => seminaryService.transfer(input),
    onSuccess: () => client.invalidateQueries({ queryKey: seminaryKeys.all }),
  })
}
