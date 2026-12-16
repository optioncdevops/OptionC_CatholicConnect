import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CfrSyncAuditRow,
  CfrSyncEntityRef,
  CfrSyncHistoryQuery,
  CfrSyncListItem,
  CfrSyncListQuery,
  CfrSyncRetryInput,
  CfrSyncRunInput,
  CfrSyncRunResult,
  CfrSyncStatusData,
} from '../types/CfrSync.types'
import type { CfrSyncController } from '../utils/cfrSyncUtils'
import { CFR_SYNC_LIMITS } from '../validators/CfrSync.validator'

const route = (controller: CfrSyncController, action: string) => apiPath('parishAcutis', controller, action)

/**
 * The CFR data sync of the Parish Acutis API (`CfrSyncDioceseController` and `CfrSyncParishController`, the same six actions each; the page passes its controller name and the kind is never sent): the overview, the list (paged, sorted, searched and filtered on the server, rule F-14), the history page of every push (same rules), the history of
 * one entity, one batch of a run and the retry of one row. A run or a retry waits for CFR, so they carry a longer timeout than the other calls. Every method returns an
 * `ApiResult` with the API's message (rule F-11). No password, secret or token is ever sent or kept here: the API takes the user from the bearer token.
 */
export const cfrSyncService = {
  /** The overview: is CFR configured, the last run and the counts of each type. */
  status: async (controller: CfrSyncController): Promise<ApiResult<CfrSyncStatusData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CfrSyncStatusData>>(route(controller, 'GetCfrSyncStatus'))),

  /** One page of the records with the status of their latest push. */
  list: async (controller: CfrSyncController, query: CfrSyncListQuery): Promise<ApiResult<PagedResult<CfrSyncListItem>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CfrSyncListItem>>>(route(controller, 'GetCfrSyncList'), { params: query })),

  /** The history of one entity, newest first (at most 50 rows). */
  audit: async (controller: CfrSyncController, entity: CfrSyncEntityRef): Promise<ApiResult<CfrSyncAuditRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CfrSyncAuditRow[]>>(route(controller, 'GetCfrSyncAudit'), { params: { entityType: entity.entityType, entityId: entity.entityId } })),

  /** One page of the history of every push of the page (organizations and users), newest first; paged, sorted, searched and filtered on the server (rule F-14). */
  history: async (controller: CfrSyncController, query: CfrSyncHistoryQuery): Promise<ApiResult<PagedResult<CfrSyncAuditRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CfrSyncAuditRow>>>(route(controller, 'GetCfrSyncHistory'), { params: query })),

  /** One batch of at most 25 rows (or its preview); a 412 means CFR is not configured. The next batch carries the `runId` and `cursor` of this answer. */
  run: async (controller: CfrSyncController, input: CfrSyncRunInput): Promise<ApiResult<CfrSyncRunResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CfrSyncRunResult>>(route(controller, 'RunCfrSync'), input, { timeout: CFR_SYNC_LIMITS.runTimeoutMs })),

  /** Pushes one entity again (a user is pushed for every organization he administers). */
  retry: async (controller: CfrSyncController, input: CfrSyncRetryInput): Promise<ApiResult<CfrSyncRunResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CfrSyncRunResult>>(route(controller, 'RetryCfrSyncRow'), { entityType: input.entityType, entityId: input.entityId }, { timeout: CFR_SYNC_LIMITS.retryTimeoutMs })),
}
