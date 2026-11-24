import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CongregationAssignmentEndingQuery,
  CongregationAssignmentEndingRow,
  CongregationAwayQuery,
  CongregationAwayRow,
  CongregationHouseReportRow,
  CongregationPlaceQuery,
  CongregationSummaryQuery,
  CongregationSummaryRow,
  CongregationWorkReportRow,
} from '../types/CongregationReport.types'

const route = (action: string) => apiPath('diocese', 'CongregationReport', action)

/**
 * The Congregation Report of the signed-in user's diocese (Diocese API, `CongregationReportController`, feature 37 that replaced the Institute Report): every tab is a read, paged,
 * sorted and searched on the server (rule F-14). The diocese comes from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const congregationReportService = {
  /** Summary tab: one row per congregation present in the diocese with its counts. */
  summary: async (query: CongregationSummaryQuery): Promise<ApiResult<PagedResult<CongregationSummaryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationSummaryRow>>>(route('GetSummary'), { params: query })),

  /** Away & Overdue tab: the members away now (status 1) or overdue (status 2), with the abroad flag. */
  awayMembers: async (query: CongregationAwayQuery): Promise<ApiResult<PagedResult<CongregationAwayRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationAwayRow>>>(route('GetAwayMembers'), { params: query })),

  /** Assignments Ending tab: the temporary assignments ending within `days` or overdue. */
  assignmentsEnding: async (query: CongregationAssignmentEndingQuery): Promise<ApiResult<PagedResult<CongregationAssignmentEndingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationAssignmentEndingRow>>>(route('GetAssignmentsEnding'), { params: query })),

  /** Houses tab: the houses of the congregations present in the diocese. */
  houses: async (query: CongregationPlaceQuery): Promise<ApiResult<PagedResult<CongregationHouseReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationHouseReportRow>>>(route('GetHouses'), { params: query })),

  /** Works tab: the works of the congregations present in the diocese. */
  works: async (query: CongregationPlaceQuery): Promise<ApiResult<PagedResult<CongregationWorkReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationWorkReportRow>>>(route('GetWorks'), { params: query })),
}
