import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MyLiveStreamList } from '../types/ParticipantLiveStream.types'

/**
 * The live streams of a Confirmed booking of the signed-in participant (Event API, `ParticipantBookingController`, the Participant token). The booking
 * id travels in the query string; the participant is never sent. The API answers 404 for a booking of another participant or one that is not Confirmed.
 * The method returns an `ApiResult` with the API's message (rule F-11).
 */
export const participantLiveStreamService = {
  /** The live streams of the event of the booking (at most 50, by start), with the join links and passcodes. */
  list: async (bookingId: number): Promise<ApiResult<MyLiveStreamList>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyLiveStreamList>>(apiPath('event', 'ParticipantBooking', 'GetMyLiveStreams'), { params: { id: bookingId } })),
}
