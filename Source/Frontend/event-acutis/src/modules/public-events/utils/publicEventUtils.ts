import type { TableState } from '@app/components/dataTable'
import type { TabItem } from '@app/components/ui'
import { formatDate, type TimeLeft } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/format'
import { emptyToUndefined, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { CheckoutLine, CheckoutSignInState, CheckoutState, LinePreview, PledgeFormValues, PledgeInput, PublicEventBase, PublicEventDetail, PublicEventQuery, PublicOffer, PublicSpeaker, PublicSponsor } from '../types/PublicEvent.types'

/** The offer types of the API (`PublicOfferResult.OfferType`). */
const OFFER_BUY_GET_FREE = 1
const OFFER_REDUCTION = 2

/** The sponsorship types of the API (`PublicSponsorResult.SponsorshipType`). */
const SPONSORSHIP_TITLE = 1

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the landing page of an event (the legacy-compatible public link: the one id on the query string, rule F-22). */
export const landingPath = (eventId: number): string => `/registration?eventId=${String(eventId)}`

/** The address of the Donate Now page of an event (a public link like the landing page: the id on the query string, the same exception to rule F-22). */
export const donatePath = (eventId: number): string => `/donate?eventId=${String(eventId)}`

/** True when the Donate Now button shows: the event raises funds, takes donations and is not completed. */
export const canDonate = (event: PublicEventDetail): boolean => event.isFundRaising && event.donationEnabled && !event.isCompleted

/** The values of an empty Donate Now form. */
export const emptyPledge = (): PledgeFormValues => ({ firstName: '', lastName: '', email: '', amount: '', message: '' })

/** The body of Donate Now from the form values and the event: texts trimmed, the amount as a number, an empty message as null. */
export const toPledgeInput = (eventId: number, values: PledgeFormValues): PledgeInput => ({
  eventId,
  firstName: values.firstName.trim(),
  lastName: values.lastName.trim(),
  email: values.email.trim(),
  amount: toNumberOrUndefined(values.amount) ?? 0,
  message: emptyToUndefined(values.message) ?? null,
})

/** The query of the find-events list from the table state; the API sorts by start date, so no sort key is sent. */
export const toPublicEventQuery = (state: TableState): PublicEventQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
})

/** The dates of an event as shown (`20 Nov 2026` or `20 Nov 2026 - 22 Nov 2026`). */
export const eventDatesText = (event: PublicEventBase): string =>
  event.endDate === '' || event.endDate === event.startDate ? formatDate(event.startDate) : `${formatDate(event.startDate)} - ${formatDate(event.endDate)}`

/** The place of an event as shown (the location, then the parish). */
export const eventPlaceText = (event: PublicEventBase): string => [event.locationName, event.parishName].filter((part) => part !== '').join(', ')

/** The name of a speaker. */
export const speakerName = (speaker: PublicSpeaker): string => `${speaker.firstName} ${speaker.lastName}`.trim()

/** The job title and organization of a speaker on one line. */
export const speakerRole = (speaker: PublicSpeaker): string => [speaker.jobTitle, speaker.organization].filter((part) => part !== null && part !== '').join(', ')

/** The sponsors of the Title type come first (the API already orders them); true for a title sponsor. */
export const isTitleSponsor = (sponsor: PublicSponsor): boolean => sponsor.sponsorshipType === SPONSORSHIP_TITLE

/** An amount with the currency of the event (`$12.50`); an unknown currency code falls back to the amount and the code. */
export const moneyText = (amount: number, currencyCode: string): string => formatMoney(amount, currencyCode)

/** The price of a ticket as the picker shows it: `Free` for a free ticket, else the amount. */
export const ticketPriceText = (isPaid: boolean, price: number, currencyCode: string): string => (isPaid ? moneyText(price, currencyCode) : 'Free')

/** What is left of a ticket as shown: `Unlimited`, `Sold Out`, or the count. */
export const remainingText = (remaining: number | null): string => (remaining === null ? 'Unlimited' : remaining === 0 ? 'Sold Out' : `${String(remaining)} Left`)

/** The per-order limits as shown (`1 - 10`). */
export const perOrderText = (min: number, max: number): string => `${String(min)} - ${String(max)}`

/** An offer as the badge shows it: `EARLY: Buy 2 Get 1 Free`, `EARLY: $5.00 Off`, `EARLY: 10% Off`. */
export const offerText = (offer: PublicOffer, currencyCode: string): string => {
  if (offer.offerType === OFFER_BUY_GET_FREE) return `${offer.code}: Buy ${String(offer.buyQuantity ?? 0)} Get ${String(offer.getQuantity ?? 0)} Free`
  if (offer.offerType === OFFER_REDUCTION) return `${offer.code}: ${moneyText(offer.value ?? 0, currencyCode)} Off`
  return `${offer.code}: ${String(offer.value ?? 0)}% Off`
}

/** The quantity a text holds: a whole number, `0` for a blank text, `undefined` for anything else (not a number, negative, a fraction). */
export const quantityOf = (text: string | undefined): number | undefined => {
  if (text === undefined || text.trim() === '') return 0
  return text.trim() === '0' ? 0 : toPositiveInt(text)
}

/** The lines of the order from the typed quantities: only tickets with a quantity above zero, in the order of the tickets. */
export const toCheckoutLines = (ticketIds: readonly number[], quantities: Readonly<Record<number, string>>): CheckoutLine[] =>
  ticketIds.flatMap((ticketId) => {
    const quantity = quantityOf(quantities[ticketId])
    return quantity !== undefined && quantity > 0 ? [{ ticketId, quantity }] : []
  })

/** The router state of `/checkout` (the contract with the bookings module). */
export const toCheckoutState = (eventId: number, lines: CheckoutLine[]): CheckoutState => ({ eventId, lines })

/** The router state of `/sign-in` that returns to `/checkout` with the order (the contract with the participant-account module). */
export const toCheckoutSignInState = (checkout: CheckoutState): CheckoutSignInState => ({ from: '/checkout', fromState: checkout })

/** The total of the order: the sum of the server prices of the lines (the booking is priced again on the server). */
export const previewTotal = (previews: readonly LinePreview[]): number => previews.reduce((sum, preview) => sum + (preview.data?.totalAmount ?? 0), 0)

/** The preview of a ticket among the line previews, or `undefined` when the ticket has no line. */
export const previewOf = (previews: readonly LinePreview[], ticketId: number): LinePreview | undefined => previews.find((preview) => preview.ticketId === ticketId)



/** How often the countdown of the landing page is read again, in milliseconds. */
export const COUNTDOWN_TICK_MS = 1000

/** One tile of the countdown: its label (`Day`, `Hour`, `Minutes`, `Seconds`) and its value with two digits (more for many days). */
export interface CountdownTile {
  label: string
  value: string
}

const TWO_DIGITS = 2

/** The four tiles of the countdown from the time left, as the legacy preview page labelled them. */
export const countdownTiles = (left: TimeLeft): CountdownTile[] => [
  { label: 'Day', value: String(left.days).padStart(TWO_DIGITS, '0') },
  { label: 'Hour', value: String(left.hours).padStart(TWO_DIGITS, '0') },
  { label: 'Minutes', value: String(left.minutes).padStart(TWO_DIGITS, '0') },
  { label: 'Seconds', value: String(left.seconds).padStart(TWO_DIGITS, '0') },
]

/** The sections of the tab bar of the landing page. */
export type EventSection = 'speakers' | 'sponsors' | 'photos'

/** The tabs of the landing page: one for each section the event has something in, in the legacy order (Speakers, Sponsors, Photo Gallery). */
export const sectionTabs = (event: PublicEventDetail): TabItem<EventSection>[] => [
  ...(event.speakers.length > 0 ? [{ key: 'speakers' as const, id: 'tabEventSpeakers', label: 'Speakers' }] : []),
  ...(event.sponsors.length > 0 ? [{ key: 'sponsors' as const, id: 'tabEventSponsors', label: 'Sponsors' }] : []),
  ...(event.photos.length > 0 ? [{ key: 'photos' as const, id: 'tabEventPhotoGallery', label: 'Photo Gallery' }] : []),
]
