import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { HouseDetail, HouseFields, HouseOptions, HousePresenceOption, HouseQuery, HouseSummary } from '../types/House.types'

const route = (controller: string, action: string) => apiPath('congregation', controller, action)

/** The largest page the API serves: the presences of one congregation within a province are far fewer. */
const PRESENCE_OPTION_PAGE_SIZE = 100

/**
 * The houses of the congregation (Congregation API, `House`, README 10.2): the scope comes from the token (a Local Superior gets the own house only and may
 * update it, not add or delete). Lists are paged, sorted and searched on the server (rule F-14); every method returns an `ApiResult` (rule F-11).
 */
export const houseService = {
  list: async (query: HouseQuery): Promise<ApiResult<PagedResult<HouseSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<HouseSummary>>>(route('House', 'GetHouses'), { params: query })),

  get: async (id: number): Promise<ApiResult<HouseDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<HouseDetail>>(route('House', 'GetHouse'), { params: { id } })),

  /** The house types, the houses of the presence (every house of the scope without one) and at most 20 parishes of its diocese whose name starts with `search`. */
  options: async (presenceId: number | undefined, search: string | undefined): Promise<ApiResult<HouseOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<HouseOptions>>(route('House', 'GetHouseOptions'), { params: { presenceId, search } })),

  /** Adds a house to a presence; the answer's data is the new id. */
  create: async (presenceId: number, fields: HouseFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('House', 'SaveHouse'), { ...fields, presenceId })),

  update: async (id: number, fields: HouseFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('House', 'UpdateHouse'), { ...fields, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('House', 'DeleteHouse'), { params: { id } })),

  /** The dioceses of the scope for the Diocese filter and select (`Presence/GetPresences`, one page of the largest size). */
  presenceOptions: async (): Promise<ApiResult<PagedResult<HousePresenceOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<HousePresenceOption>>>(route('Presence', 'GetPresences'), { params: { pageNumber: 1, pageSize: PRESENCE_OPTION_PAGE_SIZE, sortBy: 'diocese' } })),
}
