import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Matrimony, MatrimonyCertificate, MatrimonyInput, MatrimonyOptions, MatrimonyQuery, MatrimonyRow, MatrimonyUpdateInput, MatrimonyMemberOption, MatrimonyMember } from '../types/Matrimony.types'

const route = (action: string) => apiPath('parish', 'Matrimony', action)

/**
 * The Matrimony register (Parish API, `MatrimonyController`, feature 12): the entries of the signed-in user's parish, the member pickers of the form and the
 * certificate data. The list is paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const matrimonyService = {
  list: async (query: MatrimonyQuery): Promise<ApiResult<PagedResult<MatrimonyRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MatrimonyRow>>>(route('GetMatrimonies'), { params: query })),

  get: async (id: number): Promise<ApiResult<Matrimony>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Matrimony>>(route('GetMatrimony'), { params: { id } })),

  options: async (): Promise<ApiResult<MatrimonyOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MatrimonyOptions>>(route('GetMatrimonyOptions'))),

  /** One page of the live members of the parish (prefix of the last or first name). */
  searchMembers: async (query: PageQuery): Promise<ApiResult<PagedResult<MatrimonyMemberOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MatrimonyMemberOption>>>(route('SearchMatrimonyMembers'), { params: query })),

  /** The member a spouse of the form is prefilled from. */
  member: async (memberId: number): Promise<ApiResult<MatrimonyMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MatrimonyMember>>(route('GetMatrimonyMember'), { params: { memberId } })),

  /** The entry, the parish header (with the logo as base64) and the issue date of the certificate. */
  certificate: async (id: number): Promise<ApiResult<MatrimonyCertificate>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MatrimonyCertificate>>(route('GetMatrimonyCertificate'), { params: { id } })),

  /** Saves a new entry; the answer's data is the new id (201). */
  create: async (input: MatrimonyInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveMatrimony'), input)),

  update: async (input: MatrimonyUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMatrimony'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMatrimony'), { params: { id } })),
}
