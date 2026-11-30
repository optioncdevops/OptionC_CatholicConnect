import { z } from 'zod'

/*
 * Form rules of the Bishop's Message screen: a preview of the API validator (`BishopMessageDTOValidator`, authoritative) with the same limit (the dbo.BishopMessage column size).
 * The message cannot be cleared.
 */

/** Column size of dbo.BishopMessage (the formatted text is stored as HTML, so it is as long as the Pastor Message). */
export const BISHOP_MESSAGE_FIELD_LIMITS = Object.freeze({ message: 20000 } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's. */
export const BISHOP_MESSAGE_MESSAGES = Object.freeze({
  messageRequired: 'Message Is Required.',
  messageTooLong: 'Message Is Too Long.',
} as const)

/** The schema of the Bishop's Message form: the message is required and up to 20,000 characters. */
export const bishopMessageSchema = z.object({
  message: z.string().trim().min(1, BISHOP_MESSAGE_MESSAGES.messageRequired).max(BISHOP_MESSAGE_FIELD_LIMITS.message, BISHOP_MESSAGE_MESSAGES.messageTooLong),
})
