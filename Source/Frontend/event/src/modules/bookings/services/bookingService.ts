import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { participantHttp } from '@modules/participant-session'
import type { BookingAttendeesInput, BookingDetail, BookingInput, BookingListQuery, BookingProfile, MyBooking, PaymentReturnInput, PricePreview, PricePreviewQuery, PublicTicketPage, RegistrationForm } from '../types/Booking.types'

const route = (action: string) => apiPath('event', 'ParticipantBooking', action)
const publicRoute = (action: string) => apiPath('event', 'PublicEvent', action)
const accountRoute = (action: string) => apiPath('event', 'ParticipantAccount', action)

/**
 * The bookings of the signed-in participant (Event API, `ParticipantBookingController`, the Participant token) and the three anonymous reads of
 * the checkout (`PublicEventController`: tickets, registration form, price preview). Every method returns an `ApiResult` with the API's message
 * (rule F-11). The client sends only ticket lines and attendees: the server prices the order and numbers the tickets.
 */
export const bookingService = {
  tickets: async (eventId: number): Promise<ApiResult<PublicTicketPage>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<PublicTicketPage>>(publicRoute('GetTickets'), { params: { eventId } })),

  registrationForm: async (eventId: number): Promise<ApiResult<RegistrationForm>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<RegistrationForm>>(publicRoute('GetRegistrationForm'), { params: { eventId } })),

  pricePreview: async (query: PricePreviewQuery): Promise<ApiResult<PricePreview>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<PricePreview>>(publicRoute('GetPricePreview'), { params: query })),

  /** The profile of the signed-in participant (`ParticipantAccount/GetProfile`), for the first attendee of the checkout. */
  profile: async (): Promise<ApiResult<BookingProfile>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<BookingProfile>>(accountRoute('GetProfile'))),

  /** Books the tickets (201). */
  save: async (eventId: number, input: BookingInput): Promise<ApiResult<BookingDetail>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<BookingDetail>>(route('SaveBooking'), input, { params: { eventId } })),

  list: async (query: BookingListQuery): Promise<ApiResult<PagedResult<MyBooking>>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<PagedResult<MyBooking>>>(route('GetMyBookings'), { params: query })),

  get: async (id: number): Promise<ApiResult<BookingDetail>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<BookingDetail>>(route('GetMyBookingById'), { params: { id } })),

  updateAttendees: async (id: number, input: BookingAttendeesInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await participantHttp.put<ApiResponse<null>>(route('UpdateAttendees'), input, { params: { id } })),

  /** Starts the payment of a booking that waits for it; answers the payment page address (the API answers 409 while no provider is set up). */
  startPayment: async (id: number): Promise<ApiResult<string>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<string>>(route('StartPayment'), undefined, { params: { id } })),

  /** Hands the API what the payment provider sent back; the API alone decides whether the booking is paid. Answers the booking (the API answers 409 for a payment that was not completed). */
  completePayment: async (input: PaymentReturnInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<number | null>>(route('CompletePayment'), input)),
}
