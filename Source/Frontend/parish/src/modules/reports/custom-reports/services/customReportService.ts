import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CustomReport,
  CustomReportColumn,
  CustomReportData,
  CustomReportInput,
  CustomReportListRow,
  CustomReportPreviewQuery,
  CustomReportPrint,
  CustomReportQuery,
  CustomReportRunQuery,
  CustomReportType,
  CustomReportUpdateInput,
} from '../types/CustomReport.types'

const route = (action: string) => apiPath('parish', 'CustomReport', action)

/**
 * The custom reports (Parish API, `CustomReportController`, feature 70; decision P73): the column catalogue of a type, the saved reports of the parish, the
 * preview of the builder, the run, the print (at most 2,000 rows with the letterhead) and the `.xlsx` export (at most 20,000 rows). The column list of a
 * preview goes as `columnIds=1&columnIds=2` (the form the API binds). The parish is never sent: the API takes it from the token. Every JSON method returns an
 * `ApiResult` with the API's message (rule F-11); the export returns the file.
 */
export const customReportService = {
  columns: async (reportType: CustomReportType): Promise<ApiResult<CustomReportColumn[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReportColumn[]>>(route('GetCustomReportColumns'), { params: { reportType } })),

  list: async (query: CustomReportQuery): Promise<ApiResult<PagedResult<CustomReportListRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CustomReportListRow>>>(route('GetCustomReports'), { params: query })),

  get: async (id: number): Promise<ApiResult<CustomReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReport>>(route('GetCustomReport'), { params: { id } })),

  preview: async (query: CustomReportPreviewQuery): Promise<ApiResult<CustomReportData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReportData>>(route('PreviewCustomReport'), { params: query, paramsSerializer: { indexes: null } })),

  run: async (query: CustomReportRunQuery): Promise<ApiResult<CustomReportData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReportData>>(route('RunCustomReport'), { params: query })),

  print: async (id: number): Promise<ApiResult<CustomReportPrint>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CustomReportPrint>>(route('PrintCustomReport'), { params: { id } })),

  export: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('ExportCustomReport'), { params: { id }, responseType: 'blob' }),

  create: async (input: CustomReportInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCustomReport'), input)),

  update: async (input: CustomReportUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCustomReport'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCustomReport'), { params: { id } })),
}
