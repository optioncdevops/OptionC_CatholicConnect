import { z } from 'zod'

/** The column size of the note of a decision (`CertificateRequestLimits.NoteMaxLength`); the API is authoritative. */
export const CERTIFICATE_APPROVAL_LIMITS = Object.freeze({ note: 500 } as const)

/** The texts of the dialog rules (the same as the API validators, `ParishMessages`). */
export const CERTIFICATE_APPROVAL_MESSAGES = Object.freeze({
  reasonRequired: 'Reason Is Required.',
  noteTooLong: 'Note Must Be 500 Characters Or Fewer.',
} as const)

/** The schema of the decision dialog: the note is optional for an approval and required (the reason) for a rejection or a reissue. */
export const certificateDecisionSchema = (reasonRequired: boolean) =>
  z.object({
    note: z.string().max(CERTIFICATE_APPROVAL_LIMITS.note, CERTIFICATE_APPROVAL_MESSAGES.noteTooLong)
      .refine((value) => !reasonRequired || value.trim().length > 0, CERTIFICATE_APPROVAL_MESSAGES.reasonRequired),
  })
