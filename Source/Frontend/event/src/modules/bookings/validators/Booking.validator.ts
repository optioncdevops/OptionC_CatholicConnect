import { z } from 'zod'
import { digitsOnly } from '@app/utilities/inputFormat'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { BookingState, CheckoutLine, CheckoutState, RegistrationQuestion } from '../types/Booking.types'

/** The limits of a booking (`BookingLimits` of the Event API and the nvarchar sizes of Event.Attendee and Event.AttendeeAnswer); the API validator is authoritative. */
export const BOOKING_FIELD_LIMITS = Object.freeze({
  itemsMax: 50,
  quantityMin: 1,
  quantityMax: 100,
  attendeesMax: 100,
  name: 50,
  email: 255,
  answer: 1000,
  answersMax: 30,
} as const)

/** The input types of a registration question: 1 Text, 2 Radio Button, 3 Dropdown, 4 Date, 5 Email, 6 Phone, 7 Number. */
export const BOOKING_QUESTION_TYPE = Object.freeze({ text: 1, radio: 2, dropdown: 3, date: 4, email: 5, phone: 6, number: 7 } as const)

/** The format rules of the Email, Phone and Number questions: the same as `Event.fn_RegistrationAnswerInvalid` (script 147), which the API applies again. */
const ANSWER_EMAIL_PATTERN = /^[A-Za-z0-9.%+_-]+@[A-Za-z0-9%+_-][A-Za-z0-9.%+_-]*\.[A-Za-z0-9.%+_-]{2,}$/
const ANSWER_EMAIL_DOT_PROBLEM = /\.\.|^\.|\.$|\.@|@\./
const ANSWER_PHONE_PATTERN = /^\+?[0-9 ()-]+$/
const ANSWER_NUMBER_PATTERN = /^-?(\d+\.?\d*|\.\d+)$/

/** The kind of answer an Email, Phone or Number question expects, or `undefined` for the other types. */
export const typedAnswerKind = (inputType: number): 'Email Address' | 'Phone Number' | 'Number' | undefined =>
  inputType === BOOKING_QUESTION_TYPE.email ? 'Email Address' : inputType === BOOKING_QUESTION_TYPE.phone ? 'Phone Number' : inputType === BOOKING_QUESTION_TYPE.number ? 'Number' : undefined

/** True when the answer has the format of an Email, Phone or Number question (any other type: true). */
export const isValidTypedAnswer = (inputType: number, answer: string): boolean => {
  if (inputType === BOOKING_QUESTION_TYPE.email) return answer.length <= 254 && ANSWER_EMAIL_PATTERN.test(answer) && !ANSWER_EMAIL_DOT_PROBLEM.test(answer)
  if (inputType === BOOKING_QUESTION_TYPE.phone) {
    const digits = answer.replace(/\D/g, '').length
    return ANSWER_PHONE_PATTERN.test(answer) && digits >= 7 && digits <= 15
  }
  if (inputType === BOOKING_QUESTION_TYPE.number) return answer.length <= 20 && ANSWER_NUMBER_PATTERN.test(answer)
  return true
}


/** The texts of the form rules: the same as the API validators (`AttendeeBaseDTOValidator`) where the API has one. */
export const BOOKING_MESSAGES = Object.freeze({
  firstNameInvalid: 'Attendee first name is required and must be at most 50 characters.',
  lastNameInvalid: 'Attendee last name is required and must be at most 50 characters.',
  nameInvalid: 'Attendee first name and last name can only contain letters, spaces, apostrophes, hyphens and periods.',
  emailInvalid: 'Attendee email must be a valid email address of at most 255 characters.',
  attendeesInvalid: 'A booking must have 1 to 100 attendees.',
  answerTooLong: 'An answer must be at most 1000 characters.',
  /** `Attendee 2 Shirt Size is required.` */
  answerRequired: (attendeeNumber: number, label: string) => `Attendee ${String(attendeeNumber)} ${label} is required.`,
  /** `Attendee 2 Birth Date Must Be A Valid Date.` */
  /** `Attendee 2 Contact Email Must Be A Valid Email Address.` */
  answerTypedInvalid: (attendeeNumber: number, label: string, kind: string) => `Attendee ${String(attendeeNumber)} ${label} must be a valid ${kind}.`,
  answerDateInvalid: (attendeeNumber: number, label: string) => `Attendee ${String(attendeeNumber)} ${label} must be a valid date.`,
  /** `Attendee 2 Shirt Size Must Be One Of The Listed Values.` */
  answerOptionInvalid: (attendeeNumber: number, label: string) => `Attendee ${String(attendeeNumber)} ${label} must be one of the listed values.`,
} as const)

const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
const NAME_PATTERN = /^[\p{L}\p{M} '\-.]+$/u
const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

/** A value that is a whole number greater than zero. */
const isPositiveInt = (value: unknown): value is number => typeof value === 'number' && Number.isSafeInteger(value) && value > 0

/** The values of a radio button or dropdown question (the API sends them comma separated); blank parts are left out. */
export const questionOptionValues = (options: string | null | undefined): string[] =>
  (options ?? '').split(',').map((part) => part.trim()).filter((part) => part !== '')

/**
 * The router state of `/checkout` when it is usable: a positive event, 1 to 50 lines of different positive tickets with a quantity of 1 to 100 each,
 * and 1 to 100 tickets in all. Anything else gives `undefined` (the page then offers the way back to the events).
 */
export const parseCheckoutState = (state: unknown): CheckoutState | undefined => {
  const value = state as { eventId?: unknown; lines?: unknown; answers?: unknown } | null | undefined
  if (!isPositiveInt(value?.eventId) || !Array.isArray(value.lines)) return undefined
  const lines: CheckoutLine[] = []
  for (const entry of value.lines as unknown[]) {
    const line = entry as { ticketId?: unknown; quantity?: unknown } | null | undefined
    if (!isPositiveInt(line?.ticketId) || !isPositiveInt(line.quantity)) return undefined
    if (line.quantity < BOOKING_FIELD_LIMITS.quantityMin || line.quantity > BOOKING_FIELD_LIMITS.quantityMax) return undefined
    lines.push({ ticketId: line.ticketId, quantity: line.quantity })
  }
  const tickets = lines.reduce((sum, line) => sum + line.quantity, 0)
  const distinct = new Set(lines.map((line) => line.ticketId)).size === lines.length
  if (lines.length < 1 || lines.length > BOOKING_FIELD_LIMITS.itemsMax || tickets > BOOKING_FIELD_LIMITS.attendeesMax || !distinct) return undefined
  const answers: Record<string, string> = {}
  if (typeof value.answers === 'object' && value.answers !== null) {
    for (const [key, answer] of Object.entries(value.answers)) {
      if (typeof answer === 'string') answers[key] = answer
    }
  }
  return { eventId: value.eventId, lines, answers }
}

/** The router state of `/booking-confirmation` and `/edit-my-details` when it holds a booking id, else `undefined`. */
export const parseBookingState = (state: unknown): BookingState | undefined => {
  const value = state as { id?: unknown } | null | undefined
  return isPositiveInt(value?.id) ? { id: value.id } : undefined
}

/** The rule of one answer: required, at most 1000 characters, a real date, one of the listed values. Returns the message, or `undefined` when it is acceptable. */
const answerProblem = (attendeeNumber: number, question: RegistrationQuestion, answer: string): string | undefined => {
  const text = answer.trim()
  if (text === '') return question.isRequired ? BOOKING_MESSAGES.answerRequired(attendeeNumber, question.label) : undefined
  if (answer.length > BOOKING_FIELD_LIMITS.answer) return BOOKING_MESSAGES.answerTooLong
  if (question.inputType === BOOKING_QUESTION_TYPE.date && !DATE_PATTERN.test(text)) return BOOKING_MESSAGES.answerDateInvalid(attendeeNumber, question.label)
  const kind = typedAnswerKind(question.inputType)
  if (kind !== undefined && !isValidTypedAnswer(question.inputType, text)) return BOOKING_MESSAGES.answerTypedInvalid(attendeeNumber, question.label, kind)
  const isChoice = question.inputType === BOOKING_QUESTION_TYPE.radio || question.inputType === BOOKING_QUESTION_TYPE.dropdown
  if (isChoice && !questionOptionValues(question.options).includes(text)) return BOOKING_MESSAGES.answerOptionInvalid(attendeeNumber, question.label)
  return undefined
}

/**
 * The rules of the attendee blocks of the checkout and of Edit My Details, a preview of the API validators (`BookingDTOValidator`,
 * `BookingAttendeesDTOValidator`) with the same texts: 1 to 100 attendees, each with a name (1 to 50), an optional valid e-mail (at most 255) and
 * an answer to every required question. The API checks every rule again.
 */
export const attendeesSchema = (questions: readonly RegistrationQuestion[]) =>
  z
    .object({
      attendees: z
        .array(
          z.object({
            ticketId: z.number(),
            attendeeId: z.number(),
            ticketName: z.string(),
            firstName: z.string().trim().min(1, BOOKING_MESSAGES.firstNameInvalid).max(BOOKING_FIELD_LIMITS.name, BOOKING_MESSAGES.firstNameInvalid).regex(NAME_PATTERN, BOOKING_MESSAGES.nameInvalid),
            lastName: z.string().trim().min(1, BOOKING_MESSAGES.lastNameInvalid).max(BOOKING_FIELD_LIMITS.name, BOOKING_MESSAGES.lastNameInvalid).regex(NAME_PATTERN, BOOKING_MESSAGES.nameInvalid),
            email: z.string().trim().max(BOOKING_FIELD_LIMITS.email, BOOKING_MESSAGES.emailInvalid).refine((value) => value === '' || EMAIL_PATTERN.test(value), BOOKING_MESSAGES.emailInvalid),
            answers: z.array(z.string()),
          }),
        )
        .min(1, BOOKING_MESSAGES.attendeesInvalid)
        .max(BOOKING_FIELD_LIMITS.attendeesMax, BOOKING_MESSAGES.attendeesInvalid),
    })
    .superRefine((value, ctx) => {
      value.attendees.forEach((attendee, attendeeIndex) => {
        questions.forEach((question, questionIndex) => {
          const message = answerProblem(attendeeIndex + 1, question, attendee.answers[questionIndex] ?? '')
          if (message !== undefined) ctx.addIssue({ code: 'custom', path: ['attendees', attendeeIndex, 'answers', questionIndex], message })
        })
      })
    })

/** The card types the payment provider takes (`CardType` of `CardPaymentDTO`, the values of the Donor service): 1 American Express, 2 Discover, 3 MasterCard, 4 Visa. */
export const CARD_TYPE = Object.freeze({ amex: 1, discover: 2, masterCard: 3, visa: 4 } as const)

/** The name of each card type, as the read-only Card Type field shows it. */
export const CARD_TYPE_NAME: Readonly<Record<number, string>> = Object.freeze({ 1: 'American Express', 2: 'Discover', 3: 'MasterCard', 4: 'Visa' })

/** The limits of the card payment (`CardPaymentDTOValidator` of the Event API; the API validator is authoritative): digits of a card number, characters typed in the number field, the security code, the holder name and how many years ahead a card can expire. */
export const PAYMENT_FIELD_LIMITS = Object.freeze({ numberMinDigits: 13, numberMaxDigits: 19, numberTyped: 23, cvv: 3, cvvAmex: 4, name: 32, expiryYears: 20 } as const)

/** The texts of the card payment rules. */
export const PAYMENT_MESSAGES = Object.freeze({
  numberRequired: 'Card number is required.',
  numberCharacters: 'Card number can only contain digits, spaces and hyphens.',
  numberLength: 'Card number must have 13 to 19 digits.',
  numberType: 'Card number must be an American Express, Discover, MasterCard or Visa card.',
  numberLuhn: 'Card number is not valid.',
  monthRequired: 'Expiry month is required.',
  yearRequired: 'Expiry year is required.',
  expired: 'The card has expired.',
  cvvRequired: 'CVV is required.',
  cvvInvalid: 'CVV must be 3 digits (4 digits for American Express).',
  firstNameInvalid: 'Card holder first name is required and must be at most 32 characters.',
  lastNameInvalid: 'Card holder last name is required and must be at most 32 characters.',
  nameCharacters: 'Card holder name can only contain letters, spaces, apostrophes, hyphens and periods.',
} as const)

/** The card type of the digits of a card number (American Express 34 / 37, Visa 4, MasterCard 51-55 or 2221-2720, Discover 6011 / 65 / 644-649), or `undefined` when they match none. */
export const detectCardType = (digits: string): number | undefined => {
  const two = toNumberOrUndefined(digits.slice(0, 2)) ?? 0
  const three = toNumberOrUndefined(digits.slice(0, 3)) ?? 0
  const four = toNumberOrUndefined(digits.slice(0, 4)) ?? 0
  if (two === 34 || two === 37) return CARD_TYPE.amex
  if (digits.startsWith('4')) return CARD_TYPE.visa
  if ((two >= 51 && two <= 55) || (four >= 2221 && four <= 2720)) return CARD_TYPE.masterCard
  if (four === 6011 || two === 65 || (three >= 644 && three <= 649)) return CARD_TYPE.discover
  return undefined
}

/** True when the digits pass the Luhn check digit rule that every card number follows. */
export const passesLuhn = (digits: string): boolean => {
  let sum = 0
  for (let position = 0; position < digits.length; position += 1) {
    const digit = toNumberOrUndefined(digits.charAt(digits.length - 1 - position)) ?? 0
    const doubled = position % 2 === 1 ? digit * 2 : digit
    sum += doubled > 9 ? doubled - 9 : doubled
  }
  return sum % 10 === 0
}

/**
 * The rules of the card payment dialog: the number (digits, spaces and hyphens, 13 to 19 digits, a known card type, the Luhn check), an expiry that is not before this month, a security code of 3 digits
 * (4 for American Express) and the holder name. It is a preview of the API validator, which checks the same again.
 */
export const cardPaymentSchema = z
  .object({
    cardNumber: z.string().trim().min(1, PAYMENT_MESSAGES.numberRequired),
    expirationMonth: z.string().min(1, PAYMENT_MESSAGES.monthRequired),
    expirationYear: z.string().min(1, PAYMENT_MESSAGES.yearRequired),
    cvv: z.string().trim().min(1, PAYMENT_MESSAGES.cvvRequired),
    holderFirstName: z.string().trim().min(1, PAYMENT_MESSAGES.firstNameInvalid).max(PAYMENT_FIELD_LIMITS.name, PAYMENT_MESSAGES.firstNameInvalid).regex(NAME_PATTERN, PAYMENT_MESSAGES.nameCharacters),
    holderLastName: z.string().trim().min(1, PAYMENT_MESSAGES.lastNameInvalid).max(PAYMENT_FIELD_LIMITS.name, PAYMENT_MESSAGES.lastNameInvalid).regex(NAME_PATTERN, PAYMENT_MESSAGES.nameCharacters),
  })
  .superRefine((value, ctx) => {
    const digits = digitsOnly(value.cardNumber)
    const cardType = detectCardType(digits)
    if (!/^[\d -]+$/.test(value.cardNumber)) ctx.addIssue({ code: 'custom', path: ['cardNumber'], message: PAYMENT_MESSAGES.numberCharacters })
    else if (digits.length < PAYMENT_FIELD_LIMITS.numberMinDigits || digits.length > PAYMENT_FIELD_LIMITS.numberMaxDigits) ctx.addIssue({ code: 'custom', path: ['cardNumber'], message: PAYMENT_MESSAGES.numberLength })
    else if (cardType === undefined) ctx.addIssue({ code: 'custom', path: ['cardNumber'], message: PAYMENT_MESSAGES.numberType })
    else if (!passesLuhn(digits)) ctx.addIssue({ code: 'custom', path: ['cardNumber'], message: PAYMENT_MESSAGES.numberLuhn })
    const month = toNumberOrUndefined(value.expirationMonth) ?? 0
    const year = toNumberOrUndefined(value.expirationYear) ?? 0
    const now = new Date()
    if (year * 12 + month < now.getFullYear() * 12 + now.getMonth() + 1) ctx.addIssue({ code: 'custom', path: ['expirationYear'], message: PAYMENT_MESSAGES.expired })
    const cvvLength = cardType === CARD_TYPE.amex ? PAYMENT_FIELD_LIMITS.cvvAmex : PAYMENT_FIELD_LIMITS.cvv
    if (!/^\d+$/.test(value.cvv) || value.cvv.length !== cvvLength) ctx.addIssue({ code: 'custom', path: ['cvv'], message: PAYMENT_MESSAGES.cvvInvalid })
  })
