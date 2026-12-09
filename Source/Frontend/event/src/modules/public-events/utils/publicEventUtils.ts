import type { TabItem } from '@app/components/ui'
import { formatDate, type TimeLeft } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/format'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { CheckoutLine, CheckoutSignInState, CheckoutState, LinePreview, PledgeFormValues, PledgeInput, PublicEventBase, PublicEventDetail, PublicOffer, PublicSpeaker, PublicSponsor } from '../types/PublicEvent.types'

/** The offer types of the API (`PublicOfferResult.OfferType`). */
const OFFER_BUY_GET_FREE = 1
const OFFER_REDUCTION = 2

/** The sponsorship types of the API (`PublicSponsorResult.SponsorshipType`). */
const SPONSORSHIP_TITLE = 1

/** The encrypted token of the event in the address (`?e=...`), or `undefined` when there is none. */
export const linkTokenFromQuery = (value: string | null): string | undefined => (value !== null && value.trim() !== '' ? value.trim() : undefined)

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
export const toCheckoutState = (eventId: number, lines: CheckoutLine[], answers: Record<string, string>): CheckoutState => ({ eventId, lines, answers })

/** The router state of `/sign-in` that returns to `/checkout` with the order (the contract with the participant-account module). */
export const toCheckoutSignInState = (checkout: CheckoutState): CheckoutSignInState => ({ from: '/checkout', fromState: checkout })

/** The total of the order: the sum of the server prices of the lines. */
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


/** The links opened since this page was loaded: a full load (the link typed, pasted or clicked) starts empty, a move inside the app (Cancel on the checkout) keeps it. */
const openedLinks = new Set<string>()

/** True the first time a link is opened since the page was loaded, so a visit by the link starts clean and the way back from the checkout does not. */
export const isFirstOpenOfLink = (token: string): boolean => {
  if (openedLinks.has(token)) return false
  openedLinks.add(token)
  return true
}

/** True when the page now shown is the first entry of this browser tab (the link was typed, pasted or clicked), not one reached by a click inside the app such as View Details of Find Events. */
export const isEntryOfPageLoad = (): boolean => ((window.history.state as { idx?: number } | null)?.idx ?? 0) === 0

const LANDING_TOKEN_KEY = 'public-event-link'

/** Remembers the encrypted token of the event being registered for, so Cancel on the checkout can return to its landing page (the page itself never knows the token again). */
export const rememberLandingToken = (eventId: number, token: string): void => {
  try {
    sessionStorage.setItem(LANDING_TOKEN_KEY, JSON.stringify({ eventId, token }))
  } catch {
    // Session storage can be blocked: the checkout then returns to the home page.
  }
}

/** The address of the landing page of an event: its encrypted link when this visit opened it from one, else the home page. */
export const landingPath = (eventId: number): string => {
  try {
    const stored = JSON.parse(sessionStorage.getItem(LANDING_TOKEN_KEY) ?? 'null') as { eventId: number; token: string } | null
    if (stored !== null && stored.eventId === eventId) return `/registration?e=${encodeURIComponent(stored.token)}`
  } catch {
    // A blocked or damaged store is the same as no stored link.
  }
  return '/'
}

/** The input types of the registration questions: 1 Text, 2 Radio Button, 3 Dropdown, 4 Date, 5 Email, 6 Phone, 7 Number. */
export const QUESTION_TYPE = Object.freeze({ text: 1, radio: 2, dropdown: 3, date: 4, email: 5, phone: 6, number: 7 } as const)

/** The values of a radio button or dropdown question: the comma separated options, trimmed, without blanks. */
export const questionOptionValues = (options: string | null): string[] => (options ?? '').split(',').map((value) => value.trim()).filter((value) => value !== '')

/** Legacy greetings were stored with a field label in front ("Headline : ..."); the public page shows only the text the organiser wrote (QA D63). */
export const stripGreetingLabel = (text: string | null | undefined): string => (text ?? '').replace(/^\s*(?:headline|message)\s*:\s*/i, '').trim()

/** The description to show under About This Event: empty when it only repeats the headline or the message already shown above it (QA D63). */
export const aboutText = (description: string | null | undefined, shown: string[]): string => {
  const text = (description ?? '').trim()
  return shown.some((part) => part !== '' && part.toLowerCase() === text.toLowerCase()) ? '' : text
}

/** An empty pledge form. */
export const emptyPledge = (): PledgeFormValues => ({ firstName: '', lastName: '', email: '', message: '' })

/** The body of `Donate` from the form values of a valid pledge; an empty message is not sent. */
export const toPledgeInput = (eventId: number, values: PledgeFormValues): PledgeInput => ({
  eventId,
  firstName: values.firstName.trim(),
  lastName: values.lastName.trim(),
  email: values.email.trim(),
  amount: values.amount ?? 0,
  message: emptyToUndefined(values.message),
})
