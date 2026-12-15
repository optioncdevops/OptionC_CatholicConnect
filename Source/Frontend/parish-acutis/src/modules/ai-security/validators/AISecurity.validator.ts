import { z } from 'zod'

/*
 * Rules of the AI Security screen: a preview of the API validator of the review (`ReviewAISecurityEvent`). The server stays authoritative.
 */

/** The limits of the review note (the API allows at most 300 characters). */
export const AI_SECURITY_FIELD_LIMITS = Object.freeze({
  note: 300,
} as const)

/** The texts of the rules: Title Case sentences that name the field. */
export const AI_SECURITY_MESSAGES = Object.freeze({
  noteTooLong: 'Note Is Too Long.',
} as const)

/** The schema of the review dialog: the note is optional, at most 300 characters. */
export const aiSecurityReviewSchema = z.object({
  note: z.string().trim().max(AI_SECURITY_FIELD_LIMITS.note, AI_SECURITY_MESSAGES.noteTooLong),
})
