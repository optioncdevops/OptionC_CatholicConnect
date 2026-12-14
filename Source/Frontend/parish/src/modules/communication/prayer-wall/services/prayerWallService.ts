import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MyPrayerRequest, MyPrayerRequestQuery, PrayerRequestInput, PrayerWallQuery, PrayerWallRow, PrayerWallSummary } from '../types/PrayerWall.types'

const route = (action: string) => apiPath('parish', 'PrayerWall', action)

/**
 * The Prayer Wall of a member (Parish API, `PrayerWallController`, feature Prayer Wall): the intentions the parish prays for, the prayer a member offers,
 * the member's own requests and the form that adds one. The parish, the member and the visibility rules (the audience, the 30 days, the anonymous name) are
 * the API's; ids travel in the query string. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const prayerWallService = {
  /** One page of the intentions of the wall, the optional category first. */
  wall: async (query: PrayerWallQuery): Promise<ApiResult<PagedResult<PrayerWallRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PrayerWallRow>>>(route('GetPrayerWall'), { params: query })),

  /** The counts above the wall and the size of the prayer chain. */
  summary: async (): Promise<ApiResult<PrayerWallSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PrayerWallSummary>>(route('GetPrayerWallSummary'))),

  /** Records the prayer of the signed-in member for one intention. */
  pray: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('PrayForRequest'), null, { params: { id } })),

  /** Saves a new prayer request; the answer's data is the new id (201). */
  create: async (input: PrayerRequestInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SavePrayerRequest'), input)),

  /** One page of the requests of the signed-in member. */
  mine: async (query: MyPrayerRequestQuery): Promise<ApiResult<PagedResult<MyPrayerRequest>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyPrayerRequest>>>(route('GetMyPrayerRequests'), { params: query })),

  /** Closes one of the member's own active requests. */
  close: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CloseMyPrayerRequest'), null, { params: { id } })),

  /** Deletes one of the member's own requests. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMyPrayerRequest'), { params: { id } })),
}
