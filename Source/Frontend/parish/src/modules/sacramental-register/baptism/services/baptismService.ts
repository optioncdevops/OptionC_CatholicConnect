import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Baptism, BaptismCertificate, BaptismInput, BaptismOptions, BaptismQuery, BaptismRow, BaptismUpdateInput, MemberOption, SacramentMember } from '../types/Baptism.types'

const route = (action: string) => apiPath('parish', 'Baptism', action)

/**
 * The Baptism register (Parish API, `BaptismController`, feature 9): the entries of the signed-in user's parish, the member picker of the form and the
 * certificate data. The list is paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const baptismService = {
  list: async (query: BaptismQuery): Promise<ApiResult<PagedResult<BaptismRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BaptismRow>>>(route('GetBaptisms'), { params: query })),

  get: async (id: number): Promise<ApiResult<Baptism>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Baptism>>(route('GetBaptism'), { params: { id } })),

  options: async (): Promise<ApiResult<BaptismOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BaptismOptions>>(route('GetBaptismOptions'))),

  /** One page of the live members of the parish (prefix of the last or first name). */
  searchMembers: async (query: PageQuery): Promise<ApiResult<PagedResult<MemberOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MemberOption>>>(route('SearchBaptismMembers'), { params: query })),

  /** The member the form is prefilled from. */
  member: async (memberId: number): Promise<ApiResult<SacramentMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SacramentMember>>(route('GetBaptismMember'), { params: { memberId } })),

  /** The entry, the parish header (with the logo as base64) and the issue date of the certificate. */
  certificate: async (id: number): Promise<ApiResult<BaptismCertificate>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BaptismCertificate>>(route('GetBaptismCertificate'), { params: { id } })),

  /** Saves a new entry; the answer's data is the new id (201). */
  create: async (input: BaptismInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveBaptism'), input)),

  update: async (input: BaptismUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateBaptism'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteBaptism'), { params: { id } })),
}
