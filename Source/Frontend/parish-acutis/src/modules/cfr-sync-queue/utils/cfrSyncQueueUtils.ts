import type { CfrSyncQueueParishFormValues, CfrSyncQueueStatus } from '../types/CfrSyncQueue.types'

/** The route of the page (menu feature 16, "CFR Sync Queue"). */
export const CFR_SYNC_QUEUE_PATH = '/cfr-sync-queue'

/** The status values of the queue, as the API stores them. */
export const CFR_SYNC_QUEUE_STATUS = Object.freeze({ waiting: 0, givenUp: 1 } as const satisfies Record<string, CfrSyncQueueStatus>)

/** The words of the status filter and of the status pill (Title Case). */
export const CFR_SYNC_QUEUE_STATUS_LABELS: Record<CfrSyncQueueStatus, string> = { 0: 'Waiting', 1: 'Given Up' }

/** The empty Queue Parish form. */
export const emptyCfrSyncQueueParish = (): CfrSyncQueueParishFormValues => ({ parishId: '' })
