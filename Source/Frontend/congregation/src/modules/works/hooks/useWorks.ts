import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { workService } from '../services/workService'
import type { WorkFields, WorkQuery } from '../types/Work.types'

/** Query keys of the Works page; a write invalidates `all`. */
export const workKeys = {
  all: ['portal-works'] as const,
  list: (query: WorkQuery) => ['portal-works', 'list', query] as const,
  detail: (id: number) => ['portal-works', 'detail', id] as const,
  options: (presenceId: number | undefined, search: string) => ['portal-works', 'options', presenceId ?? 0, search] as const,
  presences: ['portal-works', 'presences'] as const,
}

/** One page of the works. */
export const useWorks = (query: WorkQuery) =>
  useQuery({ queryKey: workKeys.list(query), queryFn: () => workService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One work for the edit dialog; nothing is read for a new work. */
export const useWork = (id: number | undefined) =>
  useQuery({ queryKey: workKeys.detail(id ?? 0), queryFn: () => workService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The work types and the parish search of the dialog (and the Type filter), on the server as the user types. */
export const useWorkOptions = (presenceId: number | undefined, search: string) =>
  useQuery({ queryKey: workKeys.options(presenceId, search), queryFn: () => workService.options(presenceId, search || undefined), select: (result) => result.data, placeholderData: keepPreviousData })

/** The dioceses of the scope. */
export const useWorkPresences = () =>
  useQuery({ queryKey: workKeys.presences, queryFn: () => workService.presenceOptions(), select: (result) => result.data.items })

/** Adds (`id` undefined, with the presence) or updates a work. */
export function useSaveWork(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ presenceId, fields }: { presenceId: number; fields: WorkFields }): Promise<ApiResult<number | null>> =>
      id === undefined ? workService.create(presenceId, fields) : workService.update(id, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: workKeys.all }),
  })
}

export function useDeleteWork() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => workService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: workKeys.all }),
  })
}
