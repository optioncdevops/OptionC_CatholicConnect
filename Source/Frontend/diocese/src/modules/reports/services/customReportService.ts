import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CustomReport,
  CustomReportColumnGroup,
  CustomReportInput,
  CustomReportRunQuery,
  CustomReportRunResult,
  CustomReportSummary,
} from '../types/CustomReport.types'

const route = (action: string) => apiPath('diocese', 'CustomReport', action)

/**
 * The custom reports of the signed-in user's diocese (Diocese API, `CustomReportController`): the list and every run are paged, sorted and searched on the server (rule F-14), ids and
 * filters travel in the query string. The diocese, the user and the code of a report come from the token and the server, never from the request. Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const customReportService = {
  /** The reports of the diocese (search is the prefix of the name or the code). */
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<CustomReportSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CustomReportSummary>>>(route('GetCustomReports'), { params: query })),

  /** One report with the ids of its columns in display order. */
  get: async (id: number): Promise<ApiResult<CustomReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReport>>(route('GetCustomReport'), { params: { id } })),

  /** The active columns of a report type, grouped by category (a bounded list, returned whole). */
  columns: async (typeId: number): Promise<ApiResult<CustomReportColumnGroup[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReportColumnGroup[]>>(route('GetCustomReportColumns'), { params: { typeId } })),

  /** Adds a report; the answer's data is the new id. */
  create: async (input: CustomReportInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCustomReport'), input)),

  /** Updates a report: the name, the description and the columns are replaced; the type never changes, so it is not sent. */
  update: async (id: number, input: CustomReportInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCustomReport'), { id, name: input.name, description: input.description, columnIds: input.columnIds })),

  /** Deletes a report (a soft delete). */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCustomReport'), { params: { id } })),

  /** Runs a saved report (`reportId`) or the builder preview (`typeId` and `columnIds`, repeated in the query string) and answers one page of headers and rows. */
  run: async (query: CustomReportRunQuery): Promise<ApiResult<CustomReportRunResult>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReportRunResult>>(route('RunCustomReport'), { params: query, paramsSerializer: { indexes: null } })),
}
