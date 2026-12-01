import { z } from 'zod'

/*
 * Form rule of the Reject dialog: a preview of the API validator (`CongregationRequestRejectDTOValidator`, the size of
 * dbo.CongregationRequest.ReviewNote) with the same texts. The server stays authoritative (it also refuses a request that is no longer pending).
 */

/** Column size of dbo.CongregationRequest.ReviewNote (script 142); the API validator is authoritative. */
export const CONGREGATION_REQUEST_FIELD_LIMITS = Object.freeze({ reviewNote: 500 } as const)

/** The texts of the form rule: Title Case sentences (the same words as the API validator). */
export const CONGREGATION_REQUEST_MESSAGES = Object.freeze({
  reviewNoteRequired: 'A Note Is Required To Reject A Request.',
  reviewNoteTooLong: 'Note Must Be At Most 500 Characters.',
} as const)

/** The schema of the Reject dialog. */
export const rejectSchema = z.object({
  reviewNote: z.string().trim().min(1, CONGREGATION_REQUEST_MESSAGES.reviewNoteRequired).max(CONGREGATION_REQUEST_FIELD_LIMITS.reviewNote, CONGREGATION_REQUEST_MESSAGES.reviewNoteTooLong),
})
