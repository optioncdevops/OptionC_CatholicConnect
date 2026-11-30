import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { activityService } from '../services/activityService'
import type { ActivityInput } from '../types/Activity.types'
import type { ActivityOwnerConfig } from '../utils/activityUtils'

/** Query keys of the activities: one place, so a mutation invalidates exactly what it changed. Every key starts with the owner, so the five owners never share a cache entry. */
export const activityKeys = {
  all: (owner: ActivityOwnerConfig) => ['activities', owner.key] as const,
  list: (owner: ActivityOwnerConfig, ownerId: number, query: PageQuery) => ['activities', owner.key, 'list', ownerId, query] as const,
  detail: (owner: ActivityOwnerConfig, id: number) => ['activities', owner.key, 'detail', id] as const,
  options: (owner: ActivityOwnerConfig, ownerId: number, search: string) => ['activities', owner.key, 'options', ownerId, search] as const,
}

export const useActivityList = (owner: ActivityOwnerConfig, ownerId: number, query: PageQuery) =>
  useQuery({ queryKey: activityKeys.list(owner, ownerId, query), queryFn: () => activityService.list(owner, ownerId, query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useActivity = (owner: ActivityOwnerConfig, id: number | undefined) =>
  useQuery({ queryKey: activityKeys.detail(owner, id ?? 0), queryFn: () => activityService.get(owner, id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The owner's facts and the people matching `search` for the organizer select (the previous list stays while a new search loads, rule F-14). */
export const useActivityOptions = (owner: ActivityOwnerConfig, ownerId: number, search: string) =>
  useQuery({ queryKey: activityKeys.options(owner, ownerId, search), queryFn: () => activityService.options(owner, ownerId, search), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveActivity(owner: ActivityOwnerConfig, ownerId: number, id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ActivityInput): Promise<ApiResult<number | null>> => (id ? activityService.update(owner, id, input) : activityService.create(owner, ownerId, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: activityKeys.all(owner) }),
  })
}

export function useDeleteActivity(owner: ActivityOwnerConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => activityService.remove(owner, id),
    onSuccess: () => client.invalidateQueries({ queryKey: activityKeys.all(owner) }),
  })
}
