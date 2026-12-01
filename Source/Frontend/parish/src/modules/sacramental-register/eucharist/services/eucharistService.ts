import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Eucharist, EucharistCertificate, EucharistInput, EucharistOptions, EucharistQuery, EucharistRow, EucharistUpdateInput, EucharistMemberOption, EucharistMember } from '../types/Eucharist.types'

const route = (action: string) => apiPath('parish', 'Eucharist', action)

/**
 * The Holy Eucharist register (Parish API, `EucharistController`, feature 10): the entries of the signed-in user's parish, the member picker of the form and the
 * certificate data. The list is paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const eucharistService = {
  list: async (query: EucharistQuery): Promise<ApiResult<PagedResult<EucharistRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EucharistRow>>>(route('GetEucharists'), { params: query })),

  get: async (id: number): Promise<ApiResult<Eucharist>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Eucharist>>(route('GetEucharist'), { params: { id } })),

  options: async (): Promise<ApiResult<EucharistOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EucharistOptions>>(route('GetEucharistOptions'))),

  /** One page of the live members of the parish (prefix of the last or first name). */
  searchMembers: async (query: PageQuery): Promise<ApiResult<PagedResult<EucharistMemberOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EucharistMemberOption>>>(route('SearchEucharistMembers'), { params: query })),

  /** The member the form is prefilled from. */
  member: async (memberId: number): Promise<ApiResult<EucharistMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EucharistMember>>(route('GetEucharistMember'), { params: { memberId } })),

  /** The entry, the parish header (with the logo as base64) and the issue date of the certificate. */
  certificate: async (id: number): Promise<ApiResult<EucharistCertificate>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EucharistCertificate>>(route('GetEucharistCertificate'), { params: { id } })),

  /** Saves a new entry; the answer's data is the new id (201). */
  create: async (input: EucharistInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveEucharist'), input)),

  update: async (input: EucharistUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateEucharist'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteEucharist'), { params: { id } })),
}
