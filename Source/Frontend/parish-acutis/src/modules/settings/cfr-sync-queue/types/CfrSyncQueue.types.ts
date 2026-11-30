import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The status of a queue row (`CfrSyncQueueStatus` of the API): 0 waits for the background worker, 1 was given up after repeated failures. */
export type CfrSyncQueueStatus = 0 | 1

/** A row of the CFR Sync Queue page (`CfrSyncQueue/GetCfrSyncQueue`): a main parish with its missions and users waits to be sent to CFR. No password or personal value is ever in a row. */
export interface CfrSyncQueueRow {
  id: number
  parishId: number
  parishName: string
  parishCode?: string | null
  dioceseName?: string | null
  status: CfrSyncQueueStatus
  attempts: number
  nextAttemptAt: string
  lastError?: string | null
  requestedBy?: number | null
  createdAt: string
  updatedAt?: string | null
}

/** The query of the queue list: paging, search and sort of the shared `PageQuery` plus the status filter. */
export interface CfrSyncQueueListQuery extends PageQuery {
  status?: CfrSyncQueueStatus
}

/** The form of the Queue Parish dialog: the parish id as typed. */
export interface CfrSyncQueueParishFormValues {
  parishId: string
}
