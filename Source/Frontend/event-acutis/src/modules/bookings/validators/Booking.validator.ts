import { z } from 'zod'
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

/** The input types of a registration question: 1 Text, 2 Radio Button, 3 Dropdown, 4 Date. */
export const BOOKING_QUESTION_TYPE = Object.freeze({ text: 1, radio: 2, dropdown: 3, date: 4 } as const)

/** The texts of the form rules: the same as the API validators (`AttendeeBaseDTOValidator`) where the API has one. */
export const BOOKING_MESSAGES = Object.freeze({
  firstNameInvalid: 'Attendee First Name Is Required And Must Be At Most 50 Characters.',
  lastNameInvalid: 'Attendee Last Name Is Required And Must Be At Most 50 Characters.',
  emailInvalid: 'Attendee Email Must Be A Valid Email Address Of At Most 255 Characters.',
  attendeesInvalid: 'A Booking Must Have 1 To 100 Attendees.',
  answerTooLong: 'An Answer Must Be At Most 1000 Characters.',
  /** `Attendee 2 Shirt Size Is Required.` */
  answerRequired: (attendeeNumber: number, label: string) => `Attendee ${String(attendeeNumber)} ${label} Is Required.`,
  /** `Attendee 2 Birth Date Must Be A Valid Date.` */
  answerDateInvalid: (attendeeNumber: number, label: string) => `Attendee ${String(attendeeNumber)} ${label} Must Be A Valid Date.`,
  /** `Attendee 2 Shirt Size Must Be One Of The Listed Values.` */
  answerOptionInvalid: (attendeeNumber: number, label: string) => `Attendee ${String(attendeeNumber)} ${label} Must Be One Of The Listed Values.`,
} as const)

const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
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
  const value = state as { eventId?: unknown; lines?: unknown } | null | undefined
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
  return { eventId: value.eventId, lines }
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
            firstName: z.string().trim().min(1, BOOKING_MESSAGES.firstNameInvalid).max(BOOKING_FIELD_LIMITS.name, BOOKING_MESSAGES.firstNameInvalid),
            lastName: z.string().trim().min(1, BOOKING_MESSAGES.lastNameInvalid).max(BOOKING_FIELD_LIMITS.name, BOOKING_MESSAGES.lastNameInvalid),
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
