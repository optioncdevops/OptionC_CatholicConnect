import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Funeral, FuneralCertificate, FuneralInput, FuneralOptions, FuneralQuery, FuneralRow, FuneralUpdateInput, FuneralMemberOption, FuneralMember } from '../types/Funeral.types'

const route = (action: string) => apiPath('parish', 'Funeral', action)

/**
 * The Bereavement and Funerals register (Parish API, `FuneralController`, feature 15): the entries of the signed-in user's parish, the member picker of the form and the
 * certificate data. The list is paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const funeralService = {
  list: async (query: FuneralQuery): Promise<ApiResult<PagedResult<FuneralRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FuneralRow>>>(route('GetFunerals'), { params: query })),

  get: async (id: number): Promise<ApiResult<Funeral>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Funeral>>(route('GetFuneral'), { params: { id } })),

  options: async (): Promise<ApiResult<FuneralOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FuneralOptions>>(route('GetFuneralOptions'))),

  /** One page of the live members of the parish (prefix of the last or first name). */
  searchMembers: async (query: PageQuery): Promise<ApiResult<PagedResult<FuneralMemberOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FuneralMemberOption>>>(route('SearchFuneralMembers'), { params: query })),

  /** The member the form is prefilled from. */
  member: async (memberId: number): Promise<ApiResult<FuneralMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FuneralMember>>(route('GetFuneralMember'), { params: { memberId } })),

  /** The entry, the parish header (with the logo as base64) and the issue date of the certificate. */
  certificate: async (id: number): Promise<ApiResult<FuneralCertificate>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FuneralCertificate>>(route('GetFuneralCertificate'), { params: { id } })),

  /** Saves a new entry; the answer's data is the new id (201). */
  create: async (input: FuneralInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveFuneral'), input)),

  update: async (input: FuneralUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateFuneral'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteFuneral'), { params: { id } })),
}
