import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CfrSyncQueueListQuery, CfrSyncQueueRow } from '../types/CfrSyncQueue.types'

const route = (action: string) => apiPath('parishAcutis', 'CfrSyncQueue', action)

/**
 * The CFR sync queue of the Parish Acutis API (`CfrSyncQueueController`): the list (paged, sorted, searched and filtered on the server, rule F-14), queueing one parish, queueing every parish
 * that was never synced, and queueing a given-up row again. Every method returns an `ApiResult` with the API's message (rule F-11). The user comes from the bearer token, never from a body.
 */
export const cfrSyncQueueService = {
  /** One page of the parishes waiting for, or given up by, the background CFR sync. */
  list: async (query: CfrSyncQueueListQuery): Promise<ApiResult<PagedResult<CfrSyncQueueRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CfrSyncQueueRow>>>(route('GetCfrSyncQueue'), { params: query })),

  /** Queues one parish (a mission parish is queued as its main parish). */
  queueParish: async (parishId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('QueueCfrSyncParish'), { parishId })),

  /** Queues every live parish that was never accepted by CFR; the data is the number of parishes queued. */
  queuePending: async (): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('QueueCfrSyncPending'))),

  /** Queues a given-up row again. */
  retry: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('RetryCfrSyncQueueItem'), { id })),
}
