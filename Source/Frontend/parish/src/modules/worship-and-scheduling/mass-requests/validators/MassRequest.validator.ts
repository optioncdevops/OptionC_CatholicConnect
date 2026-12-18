import { z } from 'zod'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.MassRequest (script 149) and the limits of the API validators (`MassRequestLimits`); the API is authoritative. */
export const MASS_REQUEST_FIELD_LIMITS = Object.freeze({ name: 100, email: 255, mobile: 20, mobileDigits: 10, dedicatedTo: 100, intention: 100, additionalInformation: 255, reason: 500 } as const)

/** The page size of the member picker (one search returns at most this many members). */
export const MASS_REQUEST_MEMBER_PAGE_SIZE = 20

/** The requester kinds of the API (`MassRequestKind`) as the radio values. */
export const MASS_REQUEST_KINDS = Object.freeze({ family: '1', visitor: '2', member: '3' } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const MASS_REQUEST_MESSAGES = Object.freeze({
  memberRequired: 'Requested By Is Required.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Must Be 100 Characters Or Fewer.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Must Be 100 Characters Or Fewer.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  emailTooLong: 'Email Is Too Long.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  dedicatedToTooLong: 'Dedicated To Must Be 100 Characters Or Fewer.',
  intentionRequired: 'Intention Is Required.',
  intentionTooLong: 'Intention Must Be 100 Characters Or Fewer.',
  firstChoiceDateRequired: 'First Choice Date Is Required.',
  firstChoiceDatePast: 'First Choice Date Cannot Be In The Past.',
  secondChoiceDateInvalid: 'Second Choice Date Must Be After The First Choice Date.',
  additionalInformationTooLong: 'Additional Information Must Be 255 Characters Or Fewer.',
  amountRequired: 'Amount Is Required.',
  amountInvalid: 'Enter A Valid Amount Of Zero Or More With At Most Two Decimals.',
  reasonRequired: 'Reason For Rejection Is Required.',
  reasonTooLong: 'Reason For Rejection Must Be 500 Characters Or Fewer.',
  dateToBeforeDateFrom: 'Date To Cannot Be Before Date From.',
} as const)

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

/** An amount of zero or more with at most two decimals. */
const AMOUNT_PATTERN = /^\d{1,16}(\.\d{1,2})?$/

/**
 * The schema of the mass request form, a preview of the API validator with the same texts. `isMemberView` (role 10): the requester is the caller's own member,
 * so the requester, names, e-mail and mobile are not asked. Staff: a family or member request needs the member; a visitor needs both names, the e-mail and the
 * mobile; a typed e-mail or mobile must be valid. The first choice date is today or later; `savedFirstChoiceDate` is the date an existing request already has, which
 * may stay as it is when only other fields are corrected.
 */
export const massRequestSchema = (isMemberView: boolean, savedFirstChoiceDate = '') =>
  z
    .object({
      requesterKind: z.string(),
      memberId: z.string(),
      churchId: z.string(),
      firstName: z.string().trim().max(MASS_REQUEST_FIELD_LIMITS.name, MASS_REQUEST_MESSAGES.firstNameTooLong),
      lastName: z.string().trim().max(MASS_REQUEST_FIELD_LIMITS.name, MASS_REQUEST_MESSAGES.lastNameTooLong),
      email: z.string().trim().max(MASS_REQUEST_FIELD_LIMITS.email, MASS_REQUEST_MESSAGES.emailTooLong),
      mobile: z.string().trim().max(MASS_REQUEST_FIELD_LIMITS.mobile, MASS_REQUEST_MESSAGES.mobileInvalid),
      dedicatedTo: z.string().trim().max(MASS_REQUEST_FIELD_LIMITS.dedicatedTo, MASS_REQUEST_MESSAGES.dedicatedToTooLong),
      intention: z.string().trim().min(1, MASS_REQUEST_MESSAGES.intentionRequired).max(MASS_REQUEST_FIELD_LIMITS.intention, MASS_REQUEST_MESSAGES.intentionTooLong),
      firstChoiceDate: z.string().min(1, MASS_REQUEST_MESSAGES.firstChoiceDateRequired),
      secondChoiceDate: z.string(),
      additionalInformation: z.string().trim().max(MASS_REQUEST_FIELD_LIMITS.additionalInformation, MASS_REQUEST_MESSAGES.additionalInformationTooLong),
    })
    .superRefine((v, ctx) => {
      const firstChoice = isoDatePart(v.firstChoiceDate)
      if (firstChoice !== '' && firstChoice !== isoDatePart(savedFirstChoiceDate) && firstChoice < todayIsoDate())
        ctx.addIssue({ code: 'custom', path: ['firstChoiceDate'], message: MASS_REQUEST_MESSAGES.firstChoiceDatePast })
      if (v.firstChoiceDate !== '' && v.secondChoiceDate !== '' && v.secondChoiceDate <= v.firstChoiceDate)
        ctx.addIssue({ code: 'custom', path: ['secondChoiceDate'], message: MASS_REQUEST_MESSAGES.secondChoiceDateInvalid })
      if (isMemberView) return
      const isVisitor = v.requesterKind === MASS_REQUEST_KINDS.visitor
      if (!isVisitor && v.memberId === '') ctx.addIssue({ code: 'custom', path: ['memberId'], message: MASS_REQUEST_MESSAGES.memberRequired })
      if (isVisitor && v.firstName.trim() === '') ctx.addIssue({ code: 'custom', path: ['firstName'], message: MASS_REQUEST_MESSAGES.firstNameRequired })
      if (isVisitor && v.lastName.trim() === '') ctx.addIssue({ code: 'custom', path: ['lastName'], message: MASS_REQUEST_MESSAGES.lastNameRequired })
      const email = v.email.trim()
      if (isVisitor && email === '') ctx.addIssue({ code: 'custom', path: ['email'], message: MASS_REQUEST_MESSAGES.emailRequired })
      else if (email !== '' && !z.email().safeParse(email).success) ctx.addIssue({ code: 'custom', path: ['email'], message: MASS_REQUEST_MESSAGES.emailInvalid })
      const mobile = v.mobile.trim()
      if (isVisitor && mobile === '') ctx.addIssue({ code: 'custom', path: ['mobile'], message: MASS_REQUEST_MESSAGES.mobileRequired })
      else if (mobile !== '' && !PHONE_PATTERN.test(mobile))
        ctx.addIssue({ code: 'custom', path: ['mobile'], message: MASS_REQUEST_MESSAGES.mobileInvalid })
    })

/** The schema of the Approve dialog: the amount is required, zero or more, with at most two decimals. */
export const massRequestApproveSchema = z.object({
  paymentAmount: z.string().trim().min(1, MASS_REQUEST_MESSAGES.amountRequired).regex(AMOUNT_PATTERN, MASS_REQUEST_MESSAGES.amountInvalid),
})

/** The schema of the Reject dialog: the reason is required, at most 500 characters. */
export const massRequestRejectSchema = z.object({
  reason: z.string().trim().min(1, MASS_REQUEST_MESSAGES.reasonRequired).max(MASS_REQUEST_FIELD_LIMITS.reason, MASS_REQUEST_MESSAGES.reasonTooLong),
})
