import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InstitutionReportOptions, InstitutionReportQuery, InstitutionReportRow } from '../types/InstitutionReport.types'

const route = (action: string) => apiPath('diocese', 'InstitutionReport', action)

/**
 * The Institution Report of the signed-in user's diocese (Diocese API, `InstitutionReportController`, feature 74, Institutions phase IN4): paged, sorted and searched on the server
 * (rule F-14). The diocese comes from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const institutionReportService = {
  /** One page of the institutions of the diocese with the filters. */
  list: async (query: InstitutionReportQuery): Promise<ApiResult<PagedResult<InstitutionReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionReportRow>>>(route('GetInstitutionReport'), { params: query })),

  /** The Type and Located In Parish filter lists. */
  options: async (): Promise<ApiResult<InstitutionReportOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionReportOptions>>(route('GetInstitutionReportOptions'))),
}
