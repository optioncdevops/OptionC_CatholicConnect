import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AuditReportQuery, AuditReportYear } from '../types/AuditReport.types'

const route = (action: string) => apiPath('parish', 'AuditReport', action)

/**
 * Audit Report (Parish API, `AuditReportController`, feature 88): the families registered, the baptisms, the confirmations and the matrimonies of the parish
 * per year (at most 50 years). The parish is never sent. Returns an `ApiResult` with the API's message (rule F-11).
 */
export const auditReportService = {
  get: async (query: AuditReportQuery): Promise<ApiResult<AuditReportYear[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AuditReportYear[]>>(route('GetAuditReport'), { params: query })),
}
