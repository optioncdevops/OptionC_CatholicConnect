import { z } from 'zod'

/** Limits of the support message: the legacy page's limits (subject 50, message 500); the legacy API itself has none. */
export const SUPPORT_FIELD_LIMITS = Object.freeze({ subject: 50, message: 500 } as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const SUPPORT_MESSAGES = Object.freeze({
  subjectRequired: 'Subject Is Required.',
  subjectTooLong: 'Subject Must Be At Most 50 Characters.',
  subjectLineBreak: 'Subject Cannot Contain A Line Break.',
  messageRequired: 'Message Is Required.',
  messageTooLong: 'Message Must Be At Most 500 Characters.',
} as const)

/** A line break, which a mail subject cannot hold (the legacy mail service refuses it). */
const LINE_BREAK = /[\r\n]/

/** The schema of the support form: a subject of 1 to 50 characters on one line and a message of 1 to 500 characters. */
export const supportMessageSchema = z.object({
  subject: z
    .string()
    .trim()
    .min(1, SUPPORT_MESSAGES.subjectRequired)
    .max(SUPPORT_FIELD_LIMITS.subject, SUPPORT_MESSAGES.subjectTooLong)
    .refine((value) => !LINE_BREAK.test(value), SUPPORT_MESSAGES.subjectLineBreak),
  message: z.string().trim().min(1, SUPPORT_MESSAGES.messageRequired).max(SUPPORT_FIELD_LIMITS.message, SUPPORT_MESSAGES.messageTooLong),
})
