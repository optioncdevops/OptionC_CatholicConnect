import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { LiveStream, LiveStreamEventPick, LiveStreamEventPickQuery, LiveStreamInput, LiveStreamList } from '../types/LiveStream.types'

const route = (action: string) => apiPath('event', 'LiveStream', action)

/**
 * Live Streaming (Event API, `LiveStreamController`): the link-only live streams of one online event of the signed-in user's parish. The event and the
 * stream ids travel in the query string and a save is JSON; the parish and the user are never sent. The list is bounded (at most 50 streams) and
 * returned whole in one call, so it is not paged (rule F-14, backend rule 0.28). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const liveStreamService = {
  list: async (eventId: number): Promise<ApiResult<LiveStreamList>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LiveStreamList>>(route('GetLiveStreams'), { params: { eventId } })),

  get: async (eventId: number, id: number): Promise<ApiResult<LiveStream>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LiveStream>>(route('GetLiveStreamById'), { params: { eventId, id } })),

  /** Adds a live stream (201); the answer's data is the new live stream id. */
  create: async (eventId: number, input: LiveStreamInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveLiveStream'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: LiveStreamInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateLiveStream'), input, { params: { eventId, id } })),

  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteLiveStream'), { params: { eventId, id } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: LiveStreamEventPickQuery): Promise<ApiResult<PagedResult<LiveStreamEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<LiveStreamEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
