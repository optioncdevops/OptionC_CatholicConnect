import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ComplianceRenewalQuery, ComplianceRenewalRow, ComplianceSummary } from '../types/ComplianceRenewal.types'

const route = (action: string) => apiPath('institution', 'ComplianceRenewal', action)

/**
 * Compliance Renewals (Institution API, `ComplianceRenewalController`, feature 6, IN5-8): the renewal and expiry dates of the current staff, paged, sorted (`name`, `item`,
 * `kind`, `dueOn`) and searched on the server (rule F-14), and the counts. Read only. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const complianceRenewalService = {
  list: async (query: ComplianceRenewalQuery): Promise<ApiResult<PagedResult<ComplianceRenewalRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ComplianceRenewalRow>>>(route('GetComplianceRenewals'), { params: query })),

  summary: async (): Promise<ApiResult<ComplianceSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ComplianceSummary>>(route('GetComplianceSummary'))),
}
