import { z } from 'zod'
import { hasRichText } from '@app/utilities/hasRichText'
import { richTextLength } from '@app/utilities/richText'

/*
 * Form rules of the Bishop's Message screen: a preview of the API validator (`BishopMessageDTOValidator`, authoritative) with the same limit (the dbo.BishopMessage column size).
 * The message cannot be cleared.
 */

/** Column size of dbo.BishopMessage (the formatted text is stored as HTML, so it is as long as the Pastor Message). */
export const BISHOP_MESSAGE_FIELD_LIMITS = Object.freeze({ message: 20000, messageText: 1000 } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's. */
export const BISHOP_MESSAGE_MESSAGES = Object.freeze({
  messageRequired: 'Message Is Required.',
  messageTooLong: 'Message Is Too Long.',
  messageTextTooLong: 'Message Must Be 1,000 Characters Or Fewer.',
} as const)

/** The schema of the Bishop's Message form: the message is required (some text left once the tags and spaces are removed), up to 20,000 characters of HTML and 1,000 characters of text. */
export const bishopMessageSchema = z.object({
  message: z.string().trim().min(1, BISHOP_MESSAGE_MESSAGES.messageRequired).refine(hasRichText, BISHOP_MESSAGE_MESSAGES.messageRequired)
    .max(BISHOP_MESSAGE_FIELD_LIMITS.message, BISHOP_MESSAGE_MESSAGES.messageTooLong).refine((html) => richTextLength(html) <= BISHOP_MESSAGE_FIELD_LIMITS.messageText, BISHOP_MESSAGE_MESSAGES.messageTextTooLong),
})
