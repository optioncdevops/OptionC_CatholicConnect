import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Institution, InstitutionInput, InstitutionOptions, InstitutionQuery, InstitutionRow, InstitutionUpdateInput } from '../types/Institution.types'

const route = (action: string) => apiPath('parish', 'Institution', action)

/**
 * Institutions (Parish API, `InstitutionController`, feature 100): the schools, hospitals and similar bodies of the signed-in user's parish. The list is
 * paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every method returns an `ApiResult`
 * with the API's message (rule F-11).
 */
export const institutionService = {
  list: async (query: InstitutionQuery): Promise<ApiResult<PagedResult<InstitutionRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionRow>>>(route('GetInstitutions'), { params: query })),

  get: async (id: number): Promise<ApiResult<Institution>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Institution>>(route('GetInstitution'), { params: { id } })),

  options: async (): Promise<ApiResult<InstitutionOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionOptions>>(route('GetInstitutionOptions'))),

  /** Saves a new institution; the answer's data is the new id (201). */
  create: async (input: InstitutionInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveInstitution'), input)),

  update: async (input: InstitutionUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInstitution'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteInstitution'), { params: { id } })),
}
