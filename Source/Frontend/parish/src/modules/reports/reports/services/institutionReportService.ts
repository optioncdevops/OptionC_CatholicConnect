import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InstitutionReportOptions, InstitutionReportQuery, InstitutionReportRow } from '../types/InstitutionReport.types'

const route = (action: string) => apiPath('parish', 'InstitutionReport', action)

/**
 * The Institution Report of the signed-in parish (Parish API, `InstitutionReportController`, feature 128, Institutions phase IN4): paged, sorted and searched on the server
 * (rule F-14). The parish and its missions come from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const institutionReportService = {
  /** One page of the institutions the parish owns, is located in or supports, with the filters. */
  list: async (query: InstitutionReportQuery): Promise<ApiResult<PagedResult<InstitutionReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionReportRow>>>(route('GetInstitutionReport'), { params: query })),

  /** The Type and Located In Parish filter lists. */
  options: async (): Promise<ApiResult<InstitutionReportOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionReportOptions>>(route('GetInstitutionReportOptions'))),
}
