import { z } from 'zod'

/*
 * The rules of the CFR Sync Queue page: a preview of the API validators (`CfrSyncQueueParishDTOValidator`, `CfrSyncQueueRetryDTOValidator`,
 * `CfrSyncQueueQueryDTOValidator`). The server stays authoritative.
 */

/** The limits of the page: the parish id is a positive whole number of at most nine digits (the id of `dbo.Parish`). */
export const CFR_SYNC_QUEUE_LIMITS = Object.freeze({
  parishIdMaxLength: 9,
} as const)

/** The texts of the rules: Title Case sentences that name the field. */
export const CFR_SYNC_QUEUE_MESSAGES = Object.freeze({
  parishIdRequired: 'Parish Id Is Required.',
  parishIdInvalid: 'Parish Id Must Be A Positive Number.',
} as const)

/** The schema of the Queue Parish dialog: a required parish id, a positive whole number. */
export const cfrSyncQueueParishSchema = z.object({
  parishId: z.string().trim()
    .min(1, CFR_SYNC_QUEUE_MESSAGES.parishIdRequired)
    .regex(/^[1-9][0-9]*$/, CFR_SYNC_QUEUE_MESSAGES.parishIdInvalid)
    .max(CFR_SYNC_QUEUE_LIMITS.parishIdMaxLength, CFR_SYNC_QUEUE_MESSAGES.parishIdInvalid),
})
