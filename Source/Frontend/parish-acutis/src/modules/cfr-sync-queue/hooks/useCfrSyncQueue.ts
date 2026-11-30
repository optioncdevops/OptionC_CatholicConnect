import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { cfrSyncQueueService } from '../services/cfrSyncQueueService'
import type { CfrSyncQueueListQuery } from '../types/CfrSyncQueue.types'

/** Query keys of the CFR sync queue module: one place, so a mutation invalidates exactly what it changed. */
export const cfrSyncQueueKeys = {
  all: ['cfr-sync-queue'] as const,
  list: (query: CfrSyncQueueListQuery) => ['cfr-sync-queue', 'list', query] as const,
}

/** One page of the queue (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. */
export const useCfrSyncQueueList = (query: CfrSyncQueueListQuery) =>
  useQuery({ queryKey: cfrSyncQueueKeys.list(query), queryFn: () => cfrSyncQueueService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Queues one parish; the answer carries the API's message for the page's toast and the list refetches. */
export function useQueueCfrSyncParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (parishId: number): Promise<ApiResult<null>> => cfrSyncQueueService.queueParish(parishId),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: cfrSyncQueueKeys.all }) },
  })
}

/** Queues every parish that was never synced; the list refetches. */
export function useQueueCfrSyncPending() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<number>> => cfrSyncQueueService.queuePending(),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: cfrSyncQueueKeys.all }) },
  })
}

/** Queues a given-up row again; the list refetches. */
export function useRetryCfrSyncQueueItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => cfrSyncQueueService.retry(id),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: cfrSyncQueueKeys.all }) },
  })
}
