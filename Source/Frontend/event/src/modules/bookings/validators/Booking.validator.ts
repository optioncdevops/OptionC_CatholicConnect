import { z } from 'zod'
import { limitText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { BookingState, CheckoutLine, CheckoutState, PaymentOutcome, PaymentReturnInput, RegistrationQuestion } from '../types/Booking.types'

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

/** The query string names MattMoney sends back to the return page (the legacy Confirmation parameters). */
export const PAYMENT_PARAMS = Object.freeze({ paymentId: 'Id', providerReference: 'RefId', resultCode: 'ResultCode', resultDetails: 'ResultDetails', amount: 'TotalAmount' } as const)

/** Column sizes of Event.BookingPayment (`PaymentLimits` of the Event API); the API validator is authoritative. */
export const PAYMENT_FIELD_LIMITS = Object.freeze({ reference: 100, details: 500 } as const)

/** The type of the message the return page sends to the page that holds its frame. */
export const PAYMENT_MESSAGE_TYPE = 'catholic-connect-payment'

/** The return values of the payment provider in the query string, or `undefined` when there is no payment or no result code in it. */
export const parsePaymentReturn = (params: URLSearchParams): PaymentReturnInput | undefined => {
  const paymentId = toPositiveInt(params.get(PAYMENT_PARAMS.paymentId))
  const resultCode = toNumberOrUndefined(params.get(PAYMENT_PARAMS.resultCode))
  if (paymentId === undefined || resultCode === undefined) return undefined
  const reference = params.get(PAYMENT_PARAMS.providerReference)
  const details = params.get(PAYMENT_PARAMS.resultDetails)
  const amount = toNumberOrUndefined(params.get(PAYMENT_PARAMS.amount))
  return {
    paymentId,
    resultCode,
    ...(reference ? { providerReference: limitText(reference, PAYMENT_FIELD_LIMITS.reference) } : {}),
    ...(details ? { resultDetails: limitText(details, PAYMENT_FIELD_LIMITS.details) } : {}),
    ...(amount === undefined ? {} : { amount }),
  }
}

/** The outcome in a message from the payment frame, or `undefined` when the message is not one of the return page. */
export const parsePaymentMessage = (data: unknown): PaymentOutcome | undefined => {
  const value = data as { type?: unknown; bookingId?: unknown; statusCode?: unknown; statusMessage?: unknown } | null | undefined
  if (value?.type !== PAYMENT_MESSAGE_TYPE || typeof value.statusCode !== 'number' || typeof value.statusMessage !== 'string') return undefined
  return { bookingId: isPositiveInt(value.bookingId) ? value.bookingId : null, statusCode: value.statusCode, statusMessage: value.statusMessage }
}
