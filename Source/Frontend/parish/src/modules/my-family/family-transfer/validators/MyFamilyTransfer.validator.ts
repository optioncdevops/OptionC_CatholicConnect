import { z } from 'zod'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.FamilyTransferRequest (`FamilyTransferLimits`) and the page size of the destination search; the API is authoritative. */
export const MY_FAMILY_TRANSFER_LIMITS = Object.freeze({ reason: 500, remarks: 500, destinationPageSize: 20 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const MY_FAMILY_TRANSFER_MESSAGES = Object.freeze({
  destinationRequired: 'Destination Parish Is Required.',
  reasonRequired: 'Transfer Reason Is Required.',
  reasonTooLong: 'Transfer Reason Must Be 500 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
  proposedDatePast: 'Proposed Transfer Date Cannot Be In The Past.',
} as const)

/** The schema of the request dialog: a destination, a reason, an optional proposed date not before today and the remarks. */
export const myFamilyTransferSchema = () =>
  z.object({
    toParishId: z.string().min(1, MY_FAMILY_TRANSFER_MESSAGES.destinationRequired),
    reason: z.string().trim().min(1, MY_FAMILY_TRANSFER_MESSAGES.reasonRequired).max(MY_FAMILY_TRANSFER_LIMITS.reason, MY_FAMILY_TRANSFER_MESSAGES.reasonTooLong),
    proposedOn: z.string().refine((value) => value === '' || isoDatePart(value) >= todayIsoDate(), MY_FAMILY_TRANSFER_MESSAGES.proposedDatePast),
    remarks: z.string().max(MY_FAMILY_TRANSFER_LIMITS.remarks, MY_FAMILY_TRANSFER_MESSAGES.remarksTooLong),
  })
