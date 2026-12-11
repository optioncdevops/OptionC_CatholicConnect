import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InstitutionComplianceQuery, InstitutionComplianceRow, InstitutionComplianceSummary } from '../types/InstitutionCompliance.types'

const route = (action: string) => apiPath('congregation', 'InstitutionCompliance', action)

/**
 * The Safe Environment Compliance report (Congregation API, `InstitutionComplianceController`, feature 8, Provincial only, the right of the Institutions menu; Institutions phase IN5): per institution the current staff and how many are
 * compliant, due soon, expired or not cleared, paged, sorted and searched on the server (rule F-14), and the totals. The scope comes from the token. Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const institutionComplianceService = {
  list: async (query: InstitutionComplianceQuery): Promise<ApiResult<PagedResult<InstitutionComplianceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionComplianceRow>>>(route('GetInstitutionCompliance'), { params: query })),

  summary: async (): Promise<ApiResult<InstitutionComplianceSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionComplianceSummary>>(route('GetInstitutionComplianceSummary'))),
}
