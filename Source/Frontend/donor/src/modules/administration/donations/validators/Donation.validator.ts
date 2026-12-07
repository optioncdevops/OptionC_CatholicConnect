import { z } from 'zod'
import { EMAIL_MAX_LENGTH, emailProblem } from '@app/utilities/email'
import { NAME_RULE_MESSAGES, hasNoDigits } from '@app/utilities/nameRule'
import { PHONE_DIGITS } from '@app/utilities/phoneFormat'
import type { InHandFormValues } from '../types/Donation.types'

/**
 * The limits of the in-hand form and the cheque reject dialog: the API's `InHandFormValidator` / `ChequeStatusValidator` (phase 2 slice B API
 * contract; columns `dbo.UserDetails` names and e-mail varchar(50), `Ref_InKindOrGiftDetails.GiftType` varchar(100), the legacy form's 20-digit
 * check number, 17-digit account number and 8-digit amounts, description 500). The API validator is authoritative.
 */
export const DONATION_FIELD_LIMITS = Object.freeze({
  firstName: 50,
  lastName: 50,
  email: EMAIL_MAX_LENGTH,
  phoneDigits: PHONE_DIGITS,
  chequeNumber: 20,
  accountNumber: 17,
  giftType: 100,
  quantityMin: 1,
  quantityMax: 9_999,
  amountMin: 1,
  amountMax: 99_999_999.99,
  estimateMin: 0,
  estimateMax: 99_999_999.99,
  linesMax: 50,
  description: 500,
  reason: 500,
} as const)

/** The values of the radio and select controls (as text). */
export const DONOR_TYPE_IDS = Object.freeze({ individual: '1', group: '2' } as const)
export const DONATION_TYPE_IDS = Object.freeze({ cash: '1', gift: '2', check: '3' } as const)

/** The texts of the forms: the API's own texts, Title Case sentences that name the field. */
export const DONATION_MESSAGES = Object.freeze({
  /** The question of the Void / Refund dialog (the full amount only: there are no partial refunds). */
  reversalQuestion: 'Are You Sure To Reverse The Full Amount Of This Payment?',
  /** Shown when the API allows neither a void nor a refund (already reversed, or not yet settled for a refund). */
  reversalNotAvailable: 'This Payment Cannot Be Voided Or Refunded Now.',
  /** Shown when another request is voiding or refunding the payment now (the server holds the claim, script 068). */
  reversalInProgress: 'A Void Or Refund Of This Payment Is Already In Progress.',
  donorTypeInvalid: 'Select A Valid Donor Type.',
  donorRequired: 'Donor Is Required.',
  groupRequired: 'Group Is Required.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: `First Name Must Be At Most ${String(DONATION_FIELD_LIMITS.firstName)} Characters.`,
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: `Last Name Must Be At Most ${String(DONATION_FIELD_LIMITS.lastName)} Characters.`,
  phoneRequired: 'Phone Number Is Required.',
  phoneInvalid: 'Phone Number Must Be 10 Digits.',
  eventRequired: 'Event Is Required.',
  categoryRequired: 'Category Is Required.',
  donationTypeInvalid: 'Select A Valid Donation Type.',
  amountRequired: 'Amount Is Required.',
  estimateRequired: 'Estimate Amount Is Required.',
  amountRange: 'Amount Must Be Between 1.00 And 99,999,999.99.',
  estimateRange: 'Estimate Must Be Between 0.00 And 99,999,999.99.',
  amountDecimals: 'Amount Can Have At Most Two Decimals.',
  giftTypeRequired: 'Gift Type Is Required.',
  giftTypeTooLong: `Gift Type Must Be At Most ${String(DONATION_FIELD_LIMITS.giftType)} Characters.`,
  giftQuantityRequired: 'Gift Quantity Is Required.',
  quantityRange: 'Quantity Must Be Between 1 And 9,999.',
  linesTooMany: `At Most ${String(DONATION_FIELD_LIMITS.linesMax)} Items Can Be Given At Once.`,
  /** The legacy "Please put entry on inkind contribution quantity field." (the API answers 422 for an in-kind gift without a line). */
  linesRequired: 'Enter A Contribution Quantity For At Least One In Kind Gift.',
  chequeNumberRequired: 'Check Number Is Required.',
  chequeNumberInvalid: 'Check Number Must Be 1 To 20 Digits.',
  accountNumberRequired: 'Account Number Is Required.',
  accountNumberInvalid: 'Account Number Must Be 1 To 17 Digits.',
  chequeDateRequired: 'Check Date Is Required.',
  chequeDateBeforeToday: 'Check Date Cannot Be Before Today.',
  descriptionTooLong: `Description Must Be At Most ${String(DONATION_FIELD_LIMITS.description)} Characters.`,
  reasonRequired: 'Reason Is Required.',
  reasonTooLong: `Reason Must Be At Most ${String(DONATION_FIELD_LIMITS.reason)} Characters.`,
  endDateBeforeStart: 'End Date Cannot Be Less Than Start Date.',
} as const)

/** A check number of 1 to 20 digits; an account number of 1 to 17 digits. */
const CHEQUE_NUMBER = /^\d{1,20}$/
const ACCOUNT_NUMBER = /^\d{1,17}$/

/** True when the date range is empty on one side or ordered. */
export const isValidDateRange = (from: string, to: string): boolean => from === '' || to === '' || to >= from

/** True when the amount has at most two decimals. */
const hasTwoDecimalsAtMost = (value: number): boolean => Math.abs(value * 100 - Math.round(value * 100)) < 1e-6

/** The problem with an amount (a range and two decimals), or `undefined` when it is acceptable; `undefined` amount is out of range. */
const amountProblem = (value: number | undefined, min: number, max: number, rangeMessage: string): string | undefined => {
  if (value === undefined || value < min || value > max) return rangeMessage
  return hasTwoDecimalsAtMost(value) ? undefined : DONATION_MESSAGES.amountDecimals
}

/** True when the quantity is a whole number from 1 to 9,999. */
const isValidQuantity = (value: number | undefined): boolean =>
  value !== undefined && Number.isInteger(value) && value >= DONATION_FIELD_LIMITS.quantityMin && value <= DONATION_FIELD_LIMITS.quantityMax

/** True when an in-kind line was given a quantity (only those lines are sent). */
export const isGivenLine = (line: InHandFormValues['lines'][number]): boolean => line.quantity !== undefined

const lineSchema = z.object({
  itemId: z.number(),
  itemName: z.string(),
  requiredQuantity: z.number(),
  quantity: z.number().or(z.undefined()),
  estimatedAmount: z.number().or(z.undefined()),
})

/**
 * The schema of the in-hand form, a preview of the API validator with the same texts. Only the fields of the chosen path are checked: an
 * existing donor (individual: the donor; group: the group and a member) or a new one (names, e-mail, phone); an event or a category; cash and
 * check amounts from $1.00, a check's number, account and date (not before `today`, `yyyy-MM-dd`); a gift on an event with offered items
 * (`lines` not empty) needs at least one quantity, any other gift a gift type, a quantity and an estimate from $0.00.
 */
export const inHandSchema = (today: string) =>
  z
    .object({
      donationFrom: z.enum(['existing', 'new']),
      donorTypeId: z.string(),
      donorId: z.string(),
      groupId: z.string(),
      memberId: z.string(),
      firstName: z.string(),
      lastName: z.string(),
      email: z.string(),
      phoneNumber: z.string(),
      donationFor: z.enum(['event', 'organization']),
      eventId: z.string(),
      categoryId: z.string(),
      donationTypeId: z.string(),
      amount: z.number().or(z.undefined()),
      chequeNumber: z.string(),
      accountNumber: z.string(),
      chequeDate: z.string(),
      giftType: z.string(),
      giftQuantity: z.number().or(z.undefined()),
      lines: z.array(lineSchema),
      description: z.string().max(DONATION_FIELD_LIMITS.description, DONATION_MESSAGES.descriptionTooLong),
    })
    .superRefine((values, ctx) => {
      const issue = (path: (string | number)[], message: string) => { ctx.addIssue({ code: 'custom', path, message }) }

      if (values.donationFrom === 'existing') {
        if (values.donorTypeId === DONOR_TYPE_IDS.individual) {
          if (values.donorId === '') issue(['donorId'], DONATION_MESSAGES.donorRequired)
        } else if (values.donorTypeId === DONOR_TYPE_IDS.group) {
          if (values.groupId === '') issue(['groupId'], DONATION_MESSAGES.groupRequired)
          if (values.memberId === '') issue(['memberId'], DONATION_MESSAGES.donorRequired)
        } else {
          issue(['donorTypeId'], DONATION_MESSAGES.donorTypeInvalid)
        }
      } else {
        const firstName = values.firstName.trim()
        const lastName = values.lastName.trim()
        if (firstName === '') issue(['firstName'], DONATION_MESSAGES.firstNameRequired)
        else if (firstName.length > DONATION_FIELD_LIMITS.firstName) issue(['firstName'], DONATION_MESSAGES.firstNameTooLong)
        else if (!hasNoDigits(firstName)) issue(['firstName'], NAME_RULE_MESSAGES.firstName)
        if (lastName === '') issue(['lastName'], DONATION_MESSAGES.lastNameRequired)
        else if (lastName.length > DONATION_FIELD_LIMITS.lastName) issue(['lastName'], DONATION_MESSAGES.lastNameTooLong)
        else if (!hasNoDigits(lastName)) issue(['lastName'], NAME_RULE_MESSAGES.lastName)
        const emailIssue = emailProblem(values.email)
        if (emailIssue) issue(['email'], emailIssue)
        if (values.phoneNumber === '') issue(['phoneNumber'], DONATION_MESSAGES.phoneRequired)
        else if (values.phoneNumber.length !== DONATION_FIELD_LIMITS.phoneDigits) issue(['phoneNumber'], DONATION_MESSAGES.phoneInvalid)
      }

      if (values.donationFor === 'event' && values.eventId === '') issue(['eventId'], DONATION_MESSAGES.eventRequired)
      if (values.donationFor === 'organization' && values.categoryId === '') issue(['categoryId'], DONATION_MESSAGES.categoryRequired)

      if (values.donationTypeId === DONATION_TYPE_IDS.cash || values.donationTypeId === DONATION_TYPE_IDS.check) {
        const problem = amountProblem(values.amount, DONATION_FIELD_LIMITS.amountMin, DONATION_FIELD_LIMITS.amountMax, DONATION_MESSAGES.amountRange)
        if (values.amount === undefined) issue(['amount'], DONATION_MESSAGES.amountRequired)
        else if (problem) issue(['amount'], problem)
      }

      if (values.donationTypeId === DONATION_TYPE_IDS.check) {
        if (values.chequeNumber === '') issue(['chequeNumber'], DONATION_MESSAGES.chequeNumberRequired)
        else if (!CHEQUE_NUMBER.test(values.chequeNumber)) issue(['chequeNumber'], DONATION_MESSAGES.chequeNumberInvalid)
        if (values.accountNumber === '') issue(['accountNumber'], DONATION_MESSAGES.accountNumberRequired)
        else if (!ACCOUNT_NUMBER.test(values.accountNumber)) issue(['accountNumber'], DONATION_MESSAGES.accountNumberInvalid)
        if (values.chequeDate === '') issue(['chequeDate'], DONATION_MESSAGES.chequeDateRequired)
        else if (values.chequeDate < today) issue(['chequeDate'], DONATION_MESSAGES.chequeDateBeforeToday)
      } else if (values.donationTypeId === DONATION_TYPE_IDS.gift) {
        if (values.donationFor === 'event' && values.lines.length > 0) {
          const given = values.lines.filter(isGivenLine)
          if (given.length === 0) issue(['lines'], DONATION_MESSAGES.linesRequired)
          if (given.length > DONATION_FIELD_LIMITS.linesMax) issue(['lines'], DONATION_MESSAGES.linesTooMany)
          values.lines.forEach((line, index) => {
            if (!isGivenLine(line)) return
            if (!isValidQuantity(line.quantity)) issue(['lines', index, 'quantity'], DONATION_MESSAGES.quantityRange)
            const problem = amountProblem(line.estimatedAmount ?? 0, DONATION_FIELD_LIMITS.estimateMin, DONATION_FIELD_LIMITS.estimateMax, DONATION_MESSAGES.estimateRange)
            if (problem) issue(['lines', index, 'estimatedAmount'], problem)
          })
        } else {
          const giftType = values.giftType.trim()
          if (giftType === '') issue(['giftType'], DONATION_MESSAGES.giftTypeRequired)
          else if (giftType.length > DONATION_FIELD_LIMITS.giftType) issue(['giftType'], DONATION_MESSAGES.giftTypeTooLong)
          if (values.giftQuantity === undefined) issue(['giftQuantity'], DONATION_MESSAGES.giftQuantityRequired)
          else if (!isValidQuantity(values.giftQuantity)) issue(['giftQuantity'], DONATION_MESSAGES.quantityRange)
          const problem = amountProblem(values.amount, DONATION_FIELD_LIMITS.estimateMin, DONATION_FIELD_LIMITS.estimateMax, DONATION_MESSAGES.estimateRange)
          if (values.amount === undefined) issue(['amount'], DONATION_MESSAGES.estimateRequired)
          else if (problem) issue(['amount'], problem)
        }
      } else if (values.donationTypeId !== DONATION_TYPE_IDS.cash) {
        issue(['donationTypeId'], DONATION_MESSAGES.donationTypeInvalid)
      }
    })

/** The schema of the Check Reject Reason dialog: the reason is required (legacy `ChequeRejectStatus.js`), at most 500. */
export const chequeRejectSchema = z.object({
  reason: z.string().trim().min(1, DONATION_MESSAGES.reasonRequired).max(DONATION_FIELD_LIMITS.reason, DONATION_MESSAGES.reasonTooLong),
})
