import { keepPreviousData, useMutation, useQueries, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useParticipantSession } from '@modules/participant-session'
import { bookingService } from '../services/bookingService'
import type { BookingAttendeesInput, BookingDetail, BookingInput, BookingListQuery, CheckoutLine, PaymentOutcome, PaymentReturnInput, PricePreview, PricePreviewQuery } from '../types/Booking.types'
import { parsePaymentMessage } from '../validators/Booking.validator'

/** Query keys of the bookings module: one place, so a mutation invalidates exactly what it changed. */
export const bookingKeys = {
  lists: ['bookings', 'list'] as const,
  list: (query: BookingListQuery) => ['bookings', 'list', query] as const,
  details: ['bookings', 'detail'] as const,
  detail: (id: number) => ['bookings', 'detail', id] as const,
  tickets: (eventId: number) => ['bookings', 'tickets', eventId] as const,
  form: (eventId: number) => ['bookings', 'form', eventId] as const,
  pricePreview: (query: PricePreviewQuery) => ['bookings', 'pricePreview', query] as const,
  profile: ['bookings', 'profile'] as const,
}

/** Refetches My Events and the open booking after a change. */
const invalidateBookings = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: bookingKeys.lists }), client.invalidateQueries({ queryKey: bookingKeys.details })])
}

/** The ticket picker of the event (the names of the tickets and the currency); no event (id 0), no call. */
export const useBookingTickets = (eventId: number) =>
  useQuery({ queryKey: bookingKeys.tickets(eventId), queryFn: () => bookingService.tickets(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** The registration form of the event (the attendee questions); no event (id 0), no call. */
export const useRegistrationForm = (eventId: number) =>
  useQuery({ queryKey: bookingKeys.form(eventId), queryFn: () => bookingService.registrationForm(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** The profile of the signed-in participant, for the first attendee; only while signed in. */
export const useBookingProfile = () => {
  const token = useParticipantSession((s) => s.token)
  return useQuery({ queryKey: bookingKeys.profile, queryFn: () => bookingService.profile(), select: (result) => result.data, enabled: token !== null })
}

/** The server price of every line, in the order of the lines (a line is `undefined` until its price has arrived). */
export const usePricePreviews = (eventId: number, lines: readonly CheckoutLine[]) =>
  useQueries({
    queries: lines.map((line) => {
      const query: PricePreviewQuery = { eventId, ticketId: line.ticketId, quantity: line.quantity }
      return { queryKey: bookingKeys.pricePreview(query), queryFn: () => bookingService.pricePreview(query), select: (result: ApiResult<PricePreview>) => result.data, enabled: eventId > 0 }
    }),
    combine: (results) => ({
      data: results.map((result) => result.data),
      isLoading: results.some((result) => result.isLoading),
      error: results.find((result) => result.error !== null)?.error ?? null,
    }),
  })

/** One booking of the participant, read from the API every time the page opens (never from a cache). No id (0), no call. */
export const useBooking = (id: number) =>
  useQuery({ queryKey: bookingKeys.detail(id), queryFn: () => bookingService.get(id), select: (result) => result.data, enabled: id > 0, gcTime: 0, refetchOnWindowFocus: false })

/** One page of My Events; the previous rows stay on screen while the next page loads. */
export const useMyBookings = (query: BookingListQuery) =>
  useQuery({ queryKey: bookingKeys.list(query), queryFn: () => bookingService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Books the tickets; answers with the `ApiResult` (and the booking) for the page's toast; My Events refetches. */
export function useSaveBooking() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: BookingInput }): Promise<ApiResult<BookingDetail>> => bookingService.save(eventId, input),
    onSuccess: () => invalidateBookings(client),
  })
}

/** Replaces the names and answers of the attendees; answers with the `ApiResult` for the toast; the bookings refetch. */
export function useUpdateAttendees() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: BookingAttendeesInput }): Promise<ApiResult<null>> => bookingService.updateAttendees(id, input),
    onSuccess: () => invalidateBookings(client),
  })
}

/** Starts the payment of a booking; answers with the `ApiResult` (the payment page address) for the toast. */
export const useStartPayment = () => useMutation({ mutationFn: (id: number): Promise<ApiResult<string>> => bookingService.startPayment(id) })

/** Hands the API the return of the payment provider; answers the `ApiResult` (the booking) for the page; the bookings refetch. */
export function useCompletePayment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PaymentReturnInput): Promise<ApiResult<number | null>> => bookingService.completePayment(input),
    onSettled: () => invalidateBookings(client),
  })
}

/** Listens, while `active`, for the outcome the return page sends from the payment frame (same origin only) and hands it to `onOutcome`. */
export function usePaymentOutcomeListener(active: boolean, onOutcome: (outcome: PaymentOutcome) => void) {
  useEffect(() => {
    if (!active) return
    const listener = (event: MessageEvent<unknown>) => {
      const outcome = event.origin === window.location.origin ? parsePaymentMessage(event.data) : undefined
      if (outcome) onOutcome(outcome)
    }
    window.addEventListener('message', listener)
    return () => { window.removeEventListener('message', listener) }
  }, [active, onOutcome])
}
