import { z } from 'zod'

/** The limit of `PastorMessageDTOValidator`; the API is authoritative. */
export const PASTOR_MESSAGE_FIELD_LIMITS = Object.freeze({ message: 20000 } as const)

/** The texts of the form rules (the same as the API validator). */
export const PASTOR_MESSAGE_MESSAGES = Object.freeze({
  required: 'Message Is Required.',
  tooLong: 'Message Must Be 20000 Characters Or Fewer.',
} as const)

/** The schema of the form. */
export const pastorMessageSchema = z.object({
  message: z.string().trim().min(1, PASTOR_MESSAGE_MESSAGES.required).max(PASTOR_MESSAGE_FIELD_LIMITS.message, PASTOR_MESSAGE_MESSAGES.tooLong),
})