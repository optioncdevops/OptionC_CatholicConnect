import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InstitutionReportOptions, InstitutionReportQuery, InstitutionReportRow, InstitutionReportSummary } from '../types/InstitutionReport.types'

const route = (action: string) => apiPath('congregation', 'InstitutionReport', action)

/**
 * The Institution Report of the Congregation portal (Congregation API, `InstitutionReportController`, feature 8 Institutions, Provincial only, Institutions phase IN4): paged, sorted and searched on the server
 * (rule F-14). The congregation, province and house come from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const institutionReportService = {
  /** One page of the institutions the congregation owns through its presences, with the filters. */
  list: async (query: InstitutionReportQuery): Promise<ApiResult<PagedResult<InstitutionReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionReportRow>>>(route('GetInstitutionReport'), { params: query })),

  /** The counts of the Institutions tiles of the dashboard (the whole scope, no filter). */
  summary: async (): Promise<ApiResult<InstitutionReportSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionReportSummary>>(route('GetInstitutionReportSummary'))),

  /** The Type and Located In Parish filter lists. */
  options: async (): Promise<ApiResult<InstitutionReportOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionReportOptions>>(route('GetInstitutionReportOptions'))),
}
