import type { PageQuery } from '@app/api/unwrapEnvelope'

//#region Router state

/** One ticket line the public-events module hands to the checkout. */
export interface CheckoutLine {
  ticketId: number
  quantity: number
}

/** The router state of `/checkout`: the event and the ticket lines chosen on the landing page (never amounts). */
export interface CheckoutState {
  eventId: number
  lines: CheckoutLine[]
  /** The answers given on the landing page, by the question id as text; they fill the first attendee. */
  answers: Record<string, string>
}

/** The router state of `/booking-confirmation` and `/edit-my-details`: the booking. */
export interface BookingState {
  id: number
}

//#endregion

//#region Public event (the checkout reads these anonymous calls)

/** One question of the registration form (`PublicEvent/GetRegistrationForm`, `ParticipantBooking/GetMyBookingById`): input type 1 Text, 2 Radio Button, 3 Dropdown, 4 Date. */
export interface RegistrationQuestion {
  id: number
  label: string
  inputType: number
  options: string | null
  isRequired: boolean
  sortOrder: number
}

/** The registration form of a public event. */
export interface RegistrationForm {
  eventName: string
  title: string | null
  description: string | null
  questions: RegistrationQuestion[]
}

/** A ticket of the ticket picker, as far as the checkout needs it (the name of a line). */
export interface PublicTicket {
  id: number
  name: string
  isPaid: boolean
  price: number
}

/** The ticket picker of a public event (`PublicEvent/GetTickets`). */
export interface PublicTicketPage {
  eventName: string
  currencyCode: string
  registrationOpen: boolean
  tickets: PublicTicket[]
}

/** The query of `PublicEvent/GetPricePreview`. */
export interface PricePreviewQuery {
  eventId: number
  ticketId: number
  quantity: number
}

/** The server price of one line (`PublicEvent/GetPricePreview`). */
export interface PricePreview {
  ticketName: string | null
  unitPrice: number
  quantity: number
  ticketAmount: number
  discountAmount: number
  totalAmount: number
  discountCodes: string | null
}

/** The profile fields the checkout pre-fills the first attendee from (`ParticipantAccount/GetProfile`). */
export interface BookingProfile {
  email: string
  firstName: string
  lastName: string
}

//#endregion

//#region Booking bodies

/** One ticket line of the body of `SaveBooking`. */
export interface BookingItemInput {
  ticketId: number
  quantity: number
}

/** One answer of an attendee; a blank answer is left out. */
export interface AttendeeAnswerInput {
  questionId: number
  answer: string
}

/** The columns every attendee input has. */
export interface AttendeeBaseInput {
  firstName: string
  lastName: string
  email: string | null
  answers: AttendeeAnswerInput[]
}

/** An attendee of a new booking: the ticket it holds. */
export interface AttendeeInput extends AttendeeBaseInput {
  ticketId: number
}

/** An attendee of an edited booking. */
export interface AttendeeUpdateInput extends AttendeeBaseInput {
  attendeeId: number
}

/** The body of `ParticipantBooking/SaveBooking`: the lines and the attendees, no amount. */
export interface BookingInput {
  items: BookingItemInput[]
  attendees: AttendeeInput[]
}

/** The body of `ParticipantBooking/UpdateAttendees`. */
export interface BookingAttendeesInput {
  attendees: AttendeeUpdateInput[]
}

//#endregion

//#region Booking results

/** The columns every booking answer shows. Dates and times are of the event's time zone. */
export interface BookingHeader {
  id: number
  bookingCode: string
  eventId: number
  eventName: string
  modeOfEvent: number
  eventStartDate: string
  eventStartTime: string
  timeZoneId: string
  status: number
  totalAmount: number
  createdAt: string
  isCompleted: boolean
}

/** A row of My Events. */
export interface MyBooking extends BookingHeader {
  ticketCount: number
}

/** One ticket line of a booking, priced by the server. */
export interface BookingItem {
  id: number
  ticketId: number
  ticketName: string
  quantity: number
  unitPrice: number
  ticketAmount: number
  discountAmount: number
  totalAmount: number
  discountCodes: string | null
}

/** One answer of an attendee. */
export interface AttendeeAnswer {
  attendeeId: number
  questionId: number
  answer: string
}

/** One attendee of a booking. */
export interface BookingAttendee {
  id: number
  ticketId: number
  ticketName: string
  ticketNumber: number
  attendeeCode: string
  firstName: string
  lastName: string
  email: string | null
  answers: AttendeeAnswer[]
}

/** One booking with its lines, attendees and the questions of the event. */
export interface BookingDetail extends BookingHeader {
  ticketAmount: number
  discountAmount: number
  participantEmail: string
  participantFirstName: string
  items: BookingItem[]
  attendees: BookingAttendee[]
  questions: RegistrationQuestion[]
}

//#endregion

//#region Forms

/** One attendee block of the checkout and of Edit My Details; `answers` follows the order of the questions (blank when not answered). */
export interface AttendeeFormValues {
  /** The ticket the attendee holds (checkout); 0 when editing. */
  ticketId: number
  /** The attendee of an existing booking (edit); 0 at checkout. */
  attendeeId: number
  ticketName: string
  firstName: string
  lastName: string
  email: string
  answers: string[]
}

/** The values of the checkout form and of the Edit My Details form. */
export interface BookingFormValues {
  attendees: AttendeeFormValues[]
}

//#endregion

/** The query of My Events: the page only (newest first). */
export type BookingListQuery = Pick<PageQuery, 'pageNumber' | 'pageSize'>

//#region Payment

/** The values of the card payment dialog, as typed: texts (the number may hold spaces). They live in the form only and are cleared when the dialog closes. */
export interface CardPaymentFormValues {
  cardNumber: string
  expirationMonth: string
  expirationYear: string
  cvv: string
  holderFirstName: string
  holderLastName: string
}

/** The body of `ParticipantBooking/PayBooking` (`CardPaymentDTO`): the card type (1 Amex, 2 Discover, 3 MasterCard, 4 Visa), the digits of the number, the expiry, the security code and the holder. Never stored or logged. */
export interface CardPaymentInput {
  cardType: number
  cardNumber: string
  expirationMonth: number
  expirationYear: number
  cvv: string
  holderFirstName: string
  holderLastName: string
}

//#endregion
