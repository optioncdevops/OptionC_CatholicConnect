import { z } from 'zod'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.FamilyTransferRequest (`FamilyTransferLimits`) and the page size of the destination search; the API is authoritative. */
export const FAMILY_TRANSFER_LIMITS = Object.freeze({ reason: 500, remarks: 500, note: 500, destinationPageSize: 20 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const FAMILY_TRANSFER_MESSAGES = Object.freeze({
  destinationRequired: 'Destination Parish Is Required.',
  reasonRequired: 'Transfer Reason Is Required.',
  reasonTooLong: 'Transfer Reason Must Be 500 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
  proposedDatePast: 'Proposed Transfer Date Cannot Be In The Past.',
  noteRequired: 'Reason Is Required.',
  noteTooLong: 'Note Must Be 500 Characters Or Fewer.',
} as const)

/** The schema of the correction dialog: a destination, a reason, an optional proposed date not before today and the remarks. */
export const familyTransferSchema = () =>
  z.object({
    toParishId: z.string().min(1, FAMILY_TRANSFER_MESSAGES.destinationRequired),
    reason: z.string().trim().min(1, FAMILY_TRANSFER_MESSAGES.reasonRequired).max(FAMILY_TRANSFER_LIMITS.reason, FAMILY_TRANSFER_MESSAGES.reasonTooLong),
    proposedOn: z.string().refine((value) => value === '' || isoDatePart(value) >= todayIsoDate(), FAMILY_TRANSFER_MESSAGES.proposedDatePast),
    remarks: z.string().max(FAMILY_TRANSFER_LIMITS.remarks, FAMILY_TRANSFER_MESSAGES.remarksTooLong),
  })

/** The schema of the decision dialog: the note is optional for an approval and an acceptance, required (the reason) for a return and a rejection. */
export const familyTransferDecisionSchema = (reasonRequired: boolean) =>
  z.object({
    note: z.string().max(FAMILY_TRANSFER_LIMITS.note, FAMILY_TRANSFER_MESSAGES.noteTooLong)
      .refine((value) => !reasonRequired || value.trim().length > 0, FAMILY_TRANSFER_MESSAGES.noteRequired),
  })
