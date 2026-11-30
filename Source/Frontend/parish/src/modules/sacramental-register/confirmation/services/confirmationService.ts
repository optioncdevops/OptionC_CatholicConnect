import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Confirmation, ConfirmationCertificate, ConfirmationInput, ConfirmationOptions, ConfirmationQuery, ConfirmationRow, ConfirmationUpdateInput, ConfirmationMemberOption, ConfirmationMember } from '../types/Confirmation.types'

const route = (action: string) => apiPath('parish', 'Confirmation', action)

/**
 * The Confirmation register (Parish API, `ConfirmationController`, feature 11): the entries of the signed-in user's parish, the member picker of the form and the
 * certificate data. The list is paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const confirmationService = {
  list: async (query: ConfirmationQuery): Promise<ApiResult<PagedResult<ConfirmationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ConfirmationRow>>>(route('GetConfirmations'), { params: query })),

  get: async (id: number): Promise<ApiResult<Confirmation>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Confirmation>>(route('GetConfirmation'), { params: { id } })),

  options: async (): Promise<ApiResult<ConfirmationOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ConfirmationOptions>>(route('GetConfirmationOptions'))),

  /** One page of the live members of the parish (prefix of the last or first name). */
  searchMembers: async (query: PageQuery): Promise<ApiResult<PagedResult<ConfirmationMemberOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ConfirmationMemberOption>>>(route('SearchConfirmationMembers'), { params: query })),

  /** The member the form is prefilled from. */
  member: async (memberId: number): Promise<ApiResult<ConfirmationMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ConfirmationMember>>(route('GetConfirmationMember'), { params: { memberId } })),

  /** The entry, the parish header (with the logo as base64) and the issue date of the certificate. */
  certificate: async (id: number): Promise<ApiResult<ConfirmationCertificate>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ConfirmationCertificate>>(route('GetConfirmationCertificate'), { params: { id } })),

  /** Saves a new entry; the answer's data is the new id (201). */
  create: async (input: ConfirmationInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveConfirmation'), input)),

  update: async (input: ConfirmationUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateConfirmation'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteConfirmation'), { params: { id } })),
}
