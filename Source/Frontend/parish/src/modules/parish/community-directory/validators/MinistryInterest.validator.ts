import { z } from 'zod'

/** The column size of Parish.MinistryInterest.Note (script 880) and the rule of the API validator (`CommunityDirectoryLimits.InterestNoteMaxLength`, `MinistryInterestDTOValidator`); the API is authoritative. */
export const MINISTRY_INTEREST_FIELD_LIMITS = Object.freeze({ note: 1000 } as const)

/** The texts of the dialog rules (the same as the API validator, `ParishMessages`). */
export const MINISTRY_INTEREST_MESSAGES = Object.freeze({
  noteTooLong: 'Anything To Add Must Be At Most 1000 Characters.',
} as const)

/** The schema of the "I'm Interested" dialog: the note is optional. The server checks again, and also that the ministry is active, that the user does not serve in it and has not sent an interest before. */
export const ministryInterestSchema = z.object({
  note: z.string().trim().max(MINISTRY_INTEREST_FIELD_LIMITS.note, MINISTRY_INTEREST_MESSAGES.noteTooLong),
})
