import { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, EmptyState, Skeleton } from '@app/components/ui'
import { useParticipantSession } from '@modules/participant-session'
import { notify } from '@app/components/feedback'
import { usePublicEvent, usePublicRegistrationForm, usePublicTickets, useResolvePublicLink } from '../hooks/usePublicEvents'
import type { CheckoutLine } from '../types/PublicEvent.types'
import { linkTokenFromQuery, isEntryOfPageLoad, isFirstOpenOfLink, rememberLandingToken, toCheckoutSignInState, toCheckoutState } from '../utils/publicEventUtils'
import { EventDetailsCard } from './partials/EventDetailsCard'
import { EventHeroBand } from './partials/EventHeroBand'
import { EventSectionTabs } from './partials/EventSectionTabs'
import { PledgeCard } from './partials/PledgeCard'
import { RegistrationQuestionsCard } from './partials/RegistrationQuestionsCard'
import { TicketPicker } from './partials/TicketPicker'

const PAGE_TITLE = 'Event Registration'

/**
 * The landing page of a public event (`/registration?e=<token>`, and `/sharing?e=<token>` for a shared link; the token is the encrypted
 * event id made by the API (never the id itself): banner, details, speakers, sponsors, photos and the ticket picker. The server prices
 * every line; Checkout sends the order to `/checkout` when signed in, else to `/sign-in` which returns to the checkout with the same order.
 */
export default function EventLandingPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const sessionToken = useParticipantSession((s) => s.token)
  const signOutMember = useParticipantSession((s) => s.logout)
  //#endregion

  //#region States
  // The address carries the event as an encrypted token (`?e=...`); the API turns it back into the event the page reads with.
  const token = linkTokenFromQuery(params.get('e'))
  const link = useResolvePublicLink(token)
  const eventId = link.data
  const event = usePublicEvent(eventId)
  const tickets = usePublicTickets(eventId)
  const form = usePublicRegistrationForm(eventId)
  /** What the visitor answered to the registration questions, by the question id as text; the answers go with the order. */
  const [answers, setAnswers] = useState<Record<string, string>>({})
  /** The refusal of each required question that is still blank, by the question id as text; filled when Checkout is pressed. */
  const [answerErrors, setAnswerErrors] = useState<Record<string, string>>({})
  /** The API answers 404 for an event that does not exist and for one that is not open for registration: one message, not one error per call. */
  const notOpen = (!event.data && event.error instanceof ApiError && event.error.status === 404) || (link.error instanceof ApiError && link.error.status === 404)
  /** The tickets show only once registration is open; until then the page is the event details alone. */
  const ticketsOpen = event.data?.registrationOpen === true
  /** The pledge form shows for an event that raises funds, has its Donation module on and is not completed (the API checks the same). */
  const pledgesOpen = event.data !== undefined && event.data.isFundRaising && event.data.donationEnabled && !event.data.isCompleted
  //#endregion

  //#region Effects
  // Opening the event by its link starts a clean visit: the participant who registered here before is signed out, so a new person can register. Coming back from the checkout (Cancel) and opening the event from Find Events (View Details) are not a new visit.
  useEffect(() => {
    if (token !== undefined && isFirstOpenOfLink(token) && isEntryOfPageLoad()) signOutMember()
  }, [token, signOutMember])
  useEffect(() => {
    if (eventId !== undefined && token !== undefined) rememberLandingToken(eventId, token)
  }, [eventId, token])
  //#endregion

  //#region Handlers
  const changeAnswer = (questionId: string, value: string) => {
    setAnswers((current) => ({ ...current, [questionId]: value }))
    setAnswerErrors((current) => ({ ...current, [questionId]: '' }))
  }

  const checkout = (lines: CheckoutLine[]) => {
    if (eventId === undefined) return
    // The required questions are answered before a ticket is bought; the checkout and the API check every answer again.
    const missing = Object.fromEntries((form.data?.questions ?? []).filter((question) => question.isRequired && (answers[String(question.id)] ?? '').trim() === '').map((question) => [String(question.id), 'This field is required.']))
    if (Object.keys(missing).length > 0) {
      setAnswerErrors(missing)
      notify.error(PAGE_TITLE, 'Answer the required registration questions before you check out.')
      return
    }
    const state = toCheckoutState(eventId, lines, answers)
    if (sessionToken) void navigate('/checkout', { state })
    else void navigate('/sign-in', { state: toCheckoutSignInState(state) })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={token === undefined}>
        <EmptyState title="Event Not Found" description="The link is not correct. Ask the organizer for the registration link of the event." />
      </Show>
      <Show when={notOpen}>
        <EmptyState title="Event Not Open For Registration" description="This event is not open for registration, or the link is not correct." />
      </Show>
      <Show when={(event.error ?? link.error) && !notOpen}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(event.error ?? link.error)}</Alert>
      </Show>
      <Show when={event.isLoading || link.isLoading}>
        <Skeleton height="lg" />
        <Skeleton height="lg" />
      </Show>
      {event.data ? (
        <>
          <EventHeroBand event={event.data} />
          <EventDetailsCard event={event.data} />
          <EventSectionTabs event={event.data} />
        </>
      ) : null}
      {ticketsOpen && !notOpen && form.data ? <RegistrationQuestionsCard form={form.data} answers={answers} errors={answerErrors} onChange={changeAnswer} /> : null}
      <Show when={ticketsOpen && tickets.error && !notOpen}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(tickets.error)}</Alert>
      </Show>
      <Show when={ticketsOpen && tickets.isLoading && !notOpen}>
        <Skeleton height="lg" />
      </Show>
      {ticketsOpen && tickets.data && eventId !== undefined ? <TicketPicker pageTitle={PAGE_TITLE} eventId={eventId} page={tickets.data} onCheckout={checkout} /> : null}
      {pledgesOpen && !notOpen && eventId !== undefined && event.data ? <PledgeCard pageTitle={PAGE_TITLE} eventId={eventId} currencyCode={event.data.currencyCode} /> : null}
    </Stack>
  )
  //#endregion
}
