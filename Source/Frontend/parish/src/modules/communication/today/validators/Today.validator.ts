import { z } from 'zod'

/** The limits of `JournalEntryDTOValidator` and `CandleDTOValidator` (the column sizes of the journal and candle tables); the API is authoritative. */
export const TODAY_FIELD_LIMITS = Object.freeze({ entry: 1000, intention: 300 } as const)

/** The texts of the rules (the same as the API validators). */
export const TODAY_MESSAGES = Object.freeze({
  entryRequired: 'Journal Entry Is Required.',
  entryTooLong: 'Journal Entry Must Be 1000 Characters Or Fewer.',
  intentionTooLong: 'Your Intention Must Be 300 Characters Or Fewer.',
} as const)

/** The schema of the journal form: a preview of the API validator with the same texts. */
export const journalEntrySchema = z.object({
  entry: z.string().trim().min(1, TODAY_MESSAGES.entryRequired).max(TODAY_FIELD_LIMITS.entry, TODAY_MESSAGES.entryTooLong),
})

/** The schema of the Light A Candle dialog; the intention is optional. */
export const candleSchema = z.object({
  intention: z.string().trim().max(TODAY_FIELD_LIMITS.intention, TODAY_MESSAGES.intentionTooLong),
})
