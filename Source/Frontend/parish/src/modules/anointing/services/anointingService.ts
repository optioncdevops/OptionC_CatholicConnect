import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Anointing, AnointingInput, AnointingOptions, AnointingQuery, AnointingRow, AnointingUpdateInput, AnointingMemberOption, AnointingMember } from '../types/Anointing.types'

const route = (action: string) => apiPath('parish', 'Anointing', action)

/**
 * The Anointing of the Sick register (Parish API, `AnointingController`, feature 14): the entries of the signed-in user's parish, and the member picker of the form (the
 * legacy register had no certificate). The list is paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const anointingService = {
  list: async (query: AnointingQuery): Promise<ApiResult<PagedResult<AnointingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AnointingRow>>>(route('GetAnointings'), { params: query })),

  get: async (id: number): Promise<ApiResult<Anointing>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Anointing>>(route('GetAnointing'), { params: { id } })),

  options: async (): Promise<ApiResult<AnointingOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AnointingOptions>>(route('GetAnointingOptions'))),

  /** One page of the live members of the parish (prefix of the last or first name). */
  searchMembers: async (query: PageQuery): Promise<ApiResult<PagedResult<AnointingMemberOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AnointingMemberOption>>>(route('SearchAnointingMembers'), { params: query })),

  /** The member the form is prefilled from. */
  member: async (memberId: number): Promise<ApiResult<AnointingMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AnointingMember>>(route('GetAnointingMember'), { params: { memberId } })),

  /** Saves a new entry; the answer's data is the new id (201). */
  create: async (input: AnointingInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveAnointing'), input)),

  update: async (input: AnointingUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateAnointing'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteAnointing'), { params: { id } })),
}
