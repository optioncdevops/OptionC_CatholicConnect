import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { EventPick, EventPickQuery, EventSettingDetail, EventSettingInput } from '../types/EventSetting.types'

const route = (action: string) => apiPath('event', 'EventSetting', action)

/**
 * Event settings (Event API, `EventSettingController`): the nine module switches of one event of the signed-in user's parish. The event id
 * travels in the query string, the save is JSON; the parish is never sent. The picker reads the event list (`Event/GetEvents`), searched on the
 * server. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const eventSettingService = {
  get: async (eventId: number): Promise<ApiResult<EventSettingDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventSettingDetail>>(route('GetEventSetting'), { params: { eventId } })),

  update: async (eventId: number, input: EventSettingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateEventSetting'), input, { params: { eventId } })),

  /** One page of the events of the parish for the picker. */
  events: async (query: EventPickQuery): Promise<ApiResult<PagedResult<EventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
