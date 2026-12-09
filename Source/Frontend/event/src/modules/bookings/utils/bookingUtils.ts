import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import type { BadgeTone } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/format'
import { digitsOnly } from '@app/utilities/inputFormat'
import { emptyToUndefined, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type {
  AttendeeAnswerInput,
  AttendeeFormValues,
  BookingAttendee,
  BookingAttendeesInput,
  BookingDetail,
  BookingFormValues,
  BookingHeader,
  BookingInput,
  BookingListQuery,
  BookingProfile,
  CardPaymentFormValues,
  CardPaymentInput,
  CheckoutLine,
  PricePreview,
  PublicTicket,
  RegistrationQuestion,
} from '../types/Booking.types'
import { CARD_TYPE_NAME, PAYMENT_FIELD_LIMITS, detectCardType, questionOptionValues } from '../validators/Booking.validator'

/** The status of a booking (`BookingStatus` of the Event API): the values are stored and never renumbered. */
export const BOOKING_STATUS = Object.freeze({ pendingPayment: 1, confirmed: 2, cancelled: 3 } as const)

/** The status of a booking as the page shows it. */
export const bookingStatusLabel = (status: number): string => {
  if (status === BOOKING_STATUS.confirmed) return 'Confirmed'
  if (status === BOOKING_STATUS.cancelled) return 'Canceled'
  if (status === BOOKING_STATUS.pendingPayment) return 'Pending Payment'
  return '-'
}

/** The badge tone of a booking status. */
export const bookingStatusTone = (status: number): BadgeTone => {
  if (status === BOOKING_STATUS.confirmed) return 'success'
  if (status === BOOKING_STATUS.cancelled) return 'danger'
  return 'warning'
}

/** True while the booking waits for its payment: the page offers Pay Now. */
export const isPendingPayment = (booking: Pick<BookingHeader, 'status'>): boolean => booking.status === BOOKING_STATUS.pendingPayment

/** True when the participant may open the surveys of the booking: only a Confirmed booking has them. */
export const hasSurveys = (booking: Pick<BookingHeader, 'status'>): boolean => booking.status === BOOKING_STATUS.confirmed

/** The mode of an online event (`ModeOfEvent` of the Event API); only an online event has live streams. */
export const EVENT_MODE_ONLINE = 1

/** True when the participant may open the live streams of the booking: a Confirmed booking of an online event. */
export const hasLiveStreams = (booking: Pick<BookingHeader, 'status' | 'modeOfEvent'>): boolean =>
  booking.status === BOOKING_STATUS.confirmed && booking.modeOfEvent === EVENT_MODE_ONLINE

/** True while the attendees of the booking can still be edited: the event is not Completed. */
export const canEditDetails = (booking: Pick<BookingHeader, 'isCompleted'>): boolean => !booking.isCompleted

/** An amount to two decimals (`12.50`); the booking answers carry no currency. */
export const amountText = (amount: number): string => formatMoney(amount)

/** The start of the event as the page shows it (`20 Nov 2026, 09:00 (America/Chicago)`), in the time zone of the event. */
export const eventStartText = (booking: Pick<BookingHeader, 'eventStartDate' | 'eventStartTime'>): string =>
  formatDateTime(`${booking.eventStartDate}T${booking.eventStartTime}`)

/** The query of My Events from the table state (the API pages only; newest first). */
export const toBookingQuery = (state: TableState): BookingListQuery => ({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize })

/** The values of a radio button or dropdown question as the options of the control. */
export const toQuestionOptions = (question: RegistrationQuestion): Option[] => questionOptionValues(question.options).map((value) => ({ value, label: value }))

/** The name of a line's ticket: the ticket picker's name, else the price preview's, else blank. */
export const lineTicketName = (ticketId: number, tickets: readonly PublicTicket[] | undefined, preview: PricePreview | undefined): string =>
  tickets?.find((ticket) => ticket.id === ticketId)?.name ?? preview?.ticketName ?? ''

/** The sum of the price previews: ticket amount, discount and total of the whole order. */
export const sumPreviews = (previews: readonly (PricePreview | undefined)[]): { ticketAmount: number; discountAmount: number; totalAmount: number } =>
  previews.reduce(
    (sum, preview) => ({
      ticketAmount: sum.ticketAmount + (preview?.ticketAmount ?? 0),
      discountAmount: sum.discountAmount + (preview?.discountAmount ?? 0),
      totalAmount: sum.totalAmount + (preview?.totalAmount ?? 0),
    }),
    { ticketAmount: 0, discountAmount: 0, totalAmount: 0 },
  )

/** The answers of an attendee that are not blank, as the body of the API wants them (a blank answer is no answer). */
const toAnswerInputs = (answers: readonly string[], questions: readonly RegistrationQuestion[]): AttendeeAnswerInput[] =>
  questions.flatMap((question, index) => {
    const answer = answers[index] ?? ''
    return answer.trim() === '' ? [] : [{ questionId: question.id, answer }]
  })

/** A blank answer for every question. */
const blankAnswers = (questions: readonly RegistrationQuestion[]): string[] => questions.map(() => '')

/** One attendee block of a ticket bought. */
const newAttendee = (ticketId: number, ticketName: string, questions: readonly RegistrationQuestion[]): AttendeeFormValues => ({
  ticketId, attendeeId: 0, ticketName, firstName: '', lastName: '', email: '', answers: blankAnswers(questions),
})

/**
 * The checkout form: one attendee block per ticket bought, in the order of the lines; the first attendee is pre-filled from the profile (name and
 * e-mail of the participant). `ticketNames` holds the name of each line's ticket in the order of the lines.
 */
export const toCheckoutValues = (lines: readonly CheckoutLine[], ticketNames: readonly string[], questions: readonly RegistrationQuestion[], profile: BookingProfile | undefined, answers: Readonly<Record<string, string>> = {}): BookingFormValues => {
  const attendees = lines.flatMap((line, lineIndex) => Array.from({ length: line.quantity }, () => newAttendee(line.ticketId, ticketNames[lineIndex] ?? '', questions)))
  const [first, ...rest] = attendees
  if (!first) return { attendees }
  return { attendees: [{ ...first, firstName: profile?.firstName ?? '', lastName: profile?.lastName ?? '', email: profile?.email ?? '', answers: questions.map((question) => answers[String(question.id)] ?? '') }, ...rest] }
}

/** The body of `SaveBooking`: the lines of the router state and the attendees; no amount, no ticket number. */
export const toBookingInput = (lines: readonly CheckoutLine[], values: BookingFormValues, questions: readonly RegistrationQuestion[]): BookingInput => ({
  items: lines.map((line) => ({ ticketId: line.ticketId, quantity: line.quantity })),
  attendees: values.attendees.map((attendee) => ({
    ticketId: attendee.ticketId,
    firstName: attendee.firstName.trim(),
    lastName: attendee.lastName.trim(),
    email: emptyToUndefined(attendee.email) ?? null,
    answers: toAnswerInputs(attendee.answers, questions),
  })),
})

/** The Edit My Details form from the booking: every attendee with the answers in the order of the questions. */
export const toEditValues = (booking: BookingDetail): BookingFormValues => ({
  attendees: booking.attendees.map((attendee) => ({
    ticketId: attendee.ticketId,
    attendeeId: attendee.id,
    ticketName: attendee.ticketName,
    firstName: attendee.firstName,
    lastName: attendee.lastName,
    email: attendee.email ?? '',
    answers: booking.questions.map((question) => attendee.answers.find((answer) => answer.questionId === question.id)?.answer ?? ''),
  })),
})

/** The body of `UpdateAttendees`: every attendee of the booking with the new names, e-mails and answers. */
export const toAttendeesInput = (values: BookingFormValues, questions: readonly RegistrationQuestion[]): BookingAttendeesInput => ({
  attendees: values.attendees.map((attendee) => ({
    attendeeId: attendee.attendeeId,
    firstName: attendee.firstName.trim(),
    lastName: attendee.lastName.trim(),
    email: emptyToUndefined(attendee.email) ?? null,
    answers: toAnswerInputs(attendee.answers, questions),
  })),
})



/** The blank values of the card payment dialog. */
export const emptyCardPayment = (): CardPaymentFormValues => ({ cardNumber: '', expirationMonth: '', expirationYear: '', cvv: '', holderFirstName: '', holderLastName: '' })

/** The months of the Expiry Month dropdown, `01` to `12`. */
export const toExpiryMonthOptions = (): Option[] => Array.from({ length: 12 }, (_, index) => ({ value: String(index + 1), label: String(index + 1).padStart(2, '0') }))

/** The years of the Expiry Year dropdown: this year and the years a card can expire in, from the clock of the browser. */
export const toExpiryYearOptions = (): Option[] => {
  const year = new Date().getFullYear()
  return Array.from({ length: PAYMENT_FIELD_LIMITS.expiryYears + 1 }, (_, index) => ({ value: String(year + index), label: String(year + index) }))
}

/** The name of the card type of a typed card number, or blank while the number is not (yet) one of a known type. */
export const cardTypeText = (cardNumber: string): string => CARD_TYPE_NAME[detectCardType(digitsOnly(cardNumber)) ?? 0] ?? ''

/** The body of `PayBooking`: the digits of the number with its card type, the expiry as numbers, the code and the trimmed holder name. */
export const toCardPaymentInput = (values: CardPaymentFormValues): CardPaymentInput => {
  const digits = digitsOnly(values.cardNumber)
  return {
    cardType: detectCardType(digits) ?? 0,
    cardNumber: digits,
    expirationMonth: toNumberOrUndefined(values.expirationMonth) ?? 0,
    expirationYear: toNumberOrUndefined(values.expirationYear) ?? 0,
    cvv: values.cvv.trim(),
    holderFirstName: values.holderFirstName.trim(),
    holderLastName: values.holderLastName.trim(),
  }
}

/** True when the participant may open and print the tickets of the booking: only a Confirmed booking has tickets. */
export const hasTickets = (booking: Pick<BookingHeader, 'status'>): boolean => booking.status === BOOKING_STATUS.confirmed

/** The line of a ticket that names it: the ticket and its number (`Adult #2`). */
export const ticketPassTitle = (attendee: Pick<BookingAttendee, 'ticketName' | 'ticketNumber'>): string => `${attendee.ticketName} #${String(attendee.ticketNumber)}`
