import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InstitutionListQuery, InstitutionOptions, InstitutionSummaryRow, InstitutionView } from '../types/Institution.types'

const route = (action: string) => apiPath('parishAcutis', 'Institution', action)

/**
 * The platform admin's read-only view of the institutions of every diocese (ParishAcutis API, `InstitutionController`, feature 18): the list is paged on the
 * server. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const institutionService = {
  list: async (query: InstitutionListQuery): Promise<ApiResult<PagedResult<InstitutionSummaryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionSummaryRow>>>(route('GetInstitutions'), { params: query })),

  get: async (id: number): Promise<ApiResult<InstitutionView>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionView>>(route('GetInstitution'), { params: { id } })),

  options: async (): Promise<ApiResult<InstitutionOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionOptions>>(route('GetInstitutionOptions'))),
}
