import { z } from 'zod'

/**
 * The note column of the Family Transfers decisions (`FamilyTransferLimits`); the API is authoritative. The correction dialog uses the Request Transfer rules
 * of `Family.validator.ts` (`familyTransferSchema`, `FAMILY_FIELD_LIMITS`), the same columns and texts.
 */
export const FAMILY_TRANSFER_LIMITS = Object.freeze({ note: 500 } as const)

/** The texts of the decision rule (the same as the API validators, `ParishMessages`). */
export const FAMILY_TRANSFER_MESSAGES = Object.freeze({
  noteRequired: 'Reason Is Required.',
  noteTooLong: 'Note Must Be 500 Characters Or Fewer.',
} as const)

/** The schema of the decision dialog: the note is optional for an approval and an acceptance, required (the reason) for a return and a rejection. */
export const familyTransferDecisionSchema = (reasonRequired: boolean) =>
  z.object({
    note: z.string().max(FAMILY_TRANSFER_LIMITS.note, FAMILY_TRANSFER_MESSAGES.noteTooLong)
      .refine((value) => !reasonRequired || value.trim().length > 0, FAMILY_TRANSFER_MESSAGES.noteRequired),
  })
