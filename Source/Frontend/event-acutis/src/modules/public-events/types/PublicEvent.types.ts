import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the public find-events list (`PublicEvent/GetEvents`): paging and the search (start of the event name). */
export type PublicEventQuery = PageQuery

/** The kinds of public image of `PublicEvent/GetEventFile` (`PublicFileKind` of the Event API). */
export const PUBLIC_FILE_KIND = Object.freeze({ image: 1, organizerLogo: 2, speaker: 3, sponsor: 4, photo: 5 } as const)

/** One kind of public image. */
export type PublicFileKind = (typeof PUBLIC_FILE_KIND)[keyof typeof PUBLIC_FILE_KIND]

/** The columns every public event answer shows (`PublicEventBaseResult`); dates are `yyyy-MM-dd`, times `HH:mm`, in the event's time zone. */
export interface PublicEventBase {
  id: number
  name: string
  modeOfEvent: number
  startDate: string
  startTime: string
  endDate: string
  timeZoneId: string
  locationName: string
  parishName: string
}

/** A row of the find-events list. */
export interface PublicEventCard extends PublicEventBase {
  coverImageId: number | null
}

/** An image or photo of a public event (the id for `GetEventFile`). */
export interface PublicImage {
  id: number
  sortOrder: number
}

/** A speaker of a public event (no e-mail address). */
export interface PublicSpeaker {
  id: number
  firstName: string
  lastName: string
  jobTitle: string | null
  organization: string | null
  profile: string | null
  hasLogo: boolean
}

/** A sponsor of a public event (no amount). */
export interface PublicSponsor {
  id: number
  name: string
  sponsorshipType: number
  hasLogo: boolean
}

/** The public page of an event (`PublicEvent/GetEvent`). */
export interface PublicEventDetail extends PublicEventBase {
  description: string
  endTime: string
  greeting1: string | null
  greeting2: string | null
  currencyCode: string
  hasOrganizerLogo: boolean
  /** True when the event raises funds: Donate Now shows only then. */
  isFundRaising: boolean
  /** True when the Donation module of the event is on. */
  donationEnabled: boolean
  isCompleted: boolean
  registrationOpen: boolean
  registrationStartDate: string | null
  registrationEndDate: string | null
  images: PublicImage[]
  speakers: PublicSpeaker[]
  sponsors: PublicSponsor[]
  photos: PublicImage[]
}

/** An offer (discount) of a ticket that is valid today. */
export interface PublicOffer {
  ticketId: number
  code: string
  offerType: number
  buyQuantity: number | null
  getQuantity: number | null
  value: number | null
  appliesTo: number | null
  ticketNumbers: string | null
  validTo: string | null
}

/** A ticket of the picker: price, what is left, the order limits, the sales period and the offers. */
export interface PublicTicket {
  id: number
  name: string
  description: string | null
  isPaid: boolean
  price: number
  quantity: number
  remaining: number | null
  minPerOrder: number
  maxPerOrder: number
  salesStartDate: string
  salesStartTime: string
  salesEndDate: string
  salesEndTime: string
  isOnSale: boolean
  offers: PublicOffer[]
}

/** The ticket picker of an event (`PublicEvent/GetTickets`). */
export interface PublicTicketPage {
  eventName: string
  currencyCode: string
  registrationOpen: boolean
  tickets: PublicTicket[]
}

/** The server price of one line (`PublicEvent/GetPricePreview`); `result` is the procedure outcome the API already turned into a status. */
export interface PricePreview {
  result: number
  ticketName: string | null
  unitPrice: number
  quantity: number
  ticketAmount: number
  discountAmount: number
  totalAmount: number
  discountCodes: string | null
}

/** The query of one price preview. */
export interface PricePreviewQuery {
  eventId: number
  ticketId: number
  quantity: number
}

/** One line of the order: a ticket and how many. */
export interface CheckoutLine {
  ticketId: number
  quantity: number
}

/** The router state of `/checkout` (the contract with the bookings module). */
export interface CheckoutState {
  eventId: number
  lines: CheckoutLine[]
}

/** The router state of `/sign-in` when the checkout needs an account (the contract with the participant-account module). */
export interface CheckoutSignInState {
  from: string
  fromState: CheckoutState
}

/** What a ticket row shows for one line: the preview or the reason it failed, while it loads or after. */
export interface LinePreview {
  ticketId: number
  data: PricePreview | undefined
  error: unknown
  isFetching: boolean
}

/** The values of the Donate Now form (a pledge): every field as text, the amount as typed. */
export interface PledgeFormValues {
  firstName: string
  lastName: string
  email: string
  amount: string
  message: string
}

/** The body of `PublicEvent/Donate`: the event and the pledge; nothing is charged. */
export interface PledgeInput {
  eventId: number
  firstName: string
  lastName: string
  email: string
  amount: number
  message: string | null
}
