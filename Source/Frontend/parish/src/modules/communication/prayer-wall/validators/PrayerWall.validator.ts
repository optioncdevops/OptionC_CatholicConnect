import { z } from 'zod'

/** The limits of `PrayerRequestDTOValidator` (the column sizes of the prayer request table); the API is authoritative. */
export const PRAYER_FIELD_LIMITS = Object.freeze({ prayFor: 150, intention: 400, postedAs: 100 } as const)

/** The texts of the form rules (the same as the API validator). */
export const PRAYER_MESSAGES = Object.freeze({
  prayForRequired: 'Pray For Is Required.',
  prayForTooLong: 'Pray For Must Be 150 Characters Or Fewer.',
  categoryRequired: 'Category Is Required.',
  intentionTooLong: 'Your Intention Must Be 400 Characters Or Fewer.',
  postedAsTooLong: 'Posted As Must Be 100 Characters Or Fewer.',
  audienceRequired: 'Audience Is Required.',
} as const)

/** The schema of the form: a preview of the API validator with the same texts. */
export const prayerRequestSchema = z.object({
  prayFor: z.string().trim().min(1, PRAYER_MESSAGES.prayForRequired).max(PRAYER_FIELD_LIMITS.prayFor, PRAYER_MESSAGES.prayForTooLong),
  category: z.string().min(1, PRAYER_MESSAGES.categoryRequired),
  intention: z.string().trim().max(PRAYER_FIELD_LIMITS.intention, PRAYER_MESSAGES.intentionTooLong),
  postedAs: z.string().trim().max(PRAYER_FIELD_LIMITS.postedAs, PRAYER_MESSAGES.postedAsTooLong),
  audience: z.string().min(1, PRAYER_MESSAGES.audienceRequired),
  isAnonymous: z.boolean(),
  includeInPrayersOfFaithful: z.boolean(),
})
