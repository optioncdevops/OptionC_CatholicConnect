import { z } from 'zod'

/** The column sizes of Parish.SacramentRequest (`SacramentRequestLimits.TextMaxLength`: the reason and the decision note); the API validators are authoritative. */
export const SACRAMENT_REQUEST_FIELD_LIMITS = Object.freeze({ reason: 500, note: 500 } as const)

/** The values Request For accepts: 2 correction only (`SacramentRequestFor` of the API; certificates are asked through My Family > Certificate Requests since phase 16 step C, decision F8). */
const REQUEST_FOR_VALUES: readonly string[] = ['2']

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const SACRAMENT_REQUEST_MESSAGES = Object.freeze({
  requestForInvalid: 'Request For Must Be Correction.',
  reasonRequired: 'Request Reason Is Required.',
  reasonTooLong: 'Request Reason Must Be 500 Characters Or Fewer.',
  rejectionReasonRequired: 'A Reason For The Rejection Is Required.',
  noteTooLong: 'The Note Must Be 500 Characters Or Fewer.',
} as const)

/** The request form: a correction, and the reason (required, at most 500 characters). */
export const sacramentRequestSchema = () =>
  z.object({
    requestFor: z.string().refine((value) => REQUEST_FOR_VALUES.includes(value), SACRAMENT_REQUEST_MESSAGES.requestForInvalid),
    reason: z.string().trim().min(1, SACRAMENT_REQUEST_MESSAGES.reasonRequired).max(SACRAMENT_REQUEST_FIELD_LIMITS.reason, SACRAMENT_REQUEST_MESSAGES.reasonTooLong),
  })

/** The approve dialog (the note is optional) and the reject dialog (the note is the reason, required); both at most 500 characters. */
export const sacramentDecisionSchema = (reject: boolean) =>
  z.object({
    note: reject
      ? z.string().trim().min(1, SACRAMENT_REQUEST_MESSAGES.rejectionReasonRequired).max(SACRAMENT_REQUEST_FIELD_LIMITS.note, SACRAMENT_REQUEST_MESSAGES.noteTooLong)
      : z.string().trim().max(SACRAMENT_REQUEST_FIELD_LIMITS.note, SACRAMENT_REQUEST_MESSAGES.noteTooLong),
  })

/** The column size of the reason of a rejected registration (`RegistrationLimits.ReasonMaxLength`); the API validator is authoritative. */
/** How long the Copy Link button shows its check icon after a copy, in milliseconds (no text is shown). */
export const REGISTRATION_LINK_DISPLAY = Object.freeze({ copiedMs: 2000 } as const)

export const REGISTRATION_DECISION_LIMITS = Object.freeze({ reason: 500 } as const)

/** The texts of the registration decision rules (the same as the API, `ParishMessages`). */
export const REGISTRATION_DECISION_MESSAGES = Object.freeze({
  reasonRequired: 'A Reason For The Rejection Is Required.',
  reasonTooLong: 'The Reason Must Be 500 Characters Or Fewer.',
} as const)

/**
 * The schema of a registration decision: a rejection needs the reason, at most 500 characters. The family of a member registration is optional (P61): without
 * one the approval creates a one-person family. The server checks everything again.
 */
export const registrationDecisionSchema = (reject: boolean) =>
  z
    .object({ familyId: z.string(), reason: z.string().trim().max(REGISTRATION_DECISION_LIMITS.reason, REGISTRATION_DECISION_MESSAGES.reasonTooLong) })
    .superRefine((v, ctx) => {
      if (reject && v.reason === '') ctx.addIssue({ code: 'custom', path: ['reason'], message: REGISTRATION_DECISION_MESSAGES.reasonRequired })
    })