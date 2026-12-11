import { z } from 'zod'

/** The limits of `NovenaJoinDTOValidator` (the column sizes of the novena join table); the API is authoritative. */
export const NOVENA_FIELD_LIMITS = Object.freeze({ intention: 200 } as const)

/** The texts of the dialog rules (the same as the API validator). */
export const NOVENA_MESSAGES = Object.freeze({
  intentionTooLong: 'Your Intention Must Be 200 Characters Or Fewer.',
  reminderInvalid: 'Enter A Valid Reminder Time.',
} as const)

/** The schema of the dialog: a preview of the API validator with the same texts; the reminder is optional. */
export const novenaJoinSchema = z.object({
  reminderTime: z.string().regex(/^([01]\d|2[0-3]):[0-5]\d$|^$/, NOVENA_MESSAGES.reminderInvalid),
  intention: z.string().trim().max(NOVENA_FIELD_LIMITS.intention, NOVENA_MESSAGES.intentionTooLong),
})
