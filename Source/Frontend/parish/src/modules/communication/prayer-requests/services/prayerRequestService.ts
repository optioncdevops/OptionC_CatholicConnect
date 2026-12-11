import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  PrayerChainMember, PrayerChainMemberInput, PrayerChainQuery, PrayerMemberOption, PrayerMemberQuery, PrayerRequestMassIntentionInput, PrayerRequestQuery, PrayerRequestRow, PrayerRequestStatusInput,
} from '../types/PrayerRequest.types'

const route = (action: string) => apiPath('parish', 'PrayerRequest', action)

/**
 * The Prayer Requests of the parish staff (Parish API, `PrayerRequestController`, feature Prayer Requests): every request with its real requester, the status
 * (hide, show, close), the Mass intention flag, the delete and the prayer chain (the members who receive the Prayer Chain Only requests). The parish is the
 * token's; ids travel in the query string, a change is JSON. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const prayerRequestService = {
  /** One page of the requests, searched, filtered and sorted on the server. */
  list: async (query: PrayerRequestQuery): Promise<ApiResult<PagedResult<PrayerRequestRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PrayerRequestRow>>>(route('GetPrayerRequests'), { params: query })),

  get: async (id: number): Promise<ApiResult<PrayerRequestRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PrayerRequestRow>>(route('GetPrayerRequest'), { params: { id } })),

  updateStatus: async (input: PrayerRequestStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdatePrayerRequestStatus'), input)),

  setMassIntention: async (input: PrayerRequestMassIntentionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetPrayerRequestMassIntention'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePrayerRequest'), { params: { id } })),

  /** One page of the members of the prayer chain. */
  chain: async (query: PrayerChainQuery): Promise<ApiResult<PagedResult<PrayerChainMember>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PrayerChainMember>>>(route('GetPrayerChainMembers'), { params: query })),

  /** Adds a member to the prayer chain; the answer's data is the new id (201). */
  addChainMember: async (input: PrayerChainMemberInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SavePrayerChainMember'), input)),

  removeChainMember: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePrayerChainMember'), { params: { id } })),

  /** One page of the members of the parish the picker offers (`MemberController`, the same list the Members page reads). */
  searchMembers: async (query: PrayerMemberQuery): Promise<ApiResult<PagedResult<PrayerMemberOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PrayerMemberOption>>>(apiPath('parish', 'Member', 'GetMembers'), { params: query })),
}
