import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DonorReportBounds, DonorReportFilter, DonorReportQuery, DonorReportRow, ReportPage, ReportSortQuery, TopDonorPage } from '../types/Report.types'

const route = (action: string) => apiPath('donor', 'DonorReport', action)

/**
 * The Donor List and Top Donor List calls of the Donor API (`DonorReportController`, Admin, phase 6 slice A); the organisation comes from the
 * token. Lists are paged, sorted and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule
 * F-11), except the exports, which are the files themselves.
 */
export const donorReportService = {
  /** The bounds of the range filters (events count, largest money total, largest whole years of membership). */
  filters: async (): Promise<ApiResult<DonorReportBounds>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorReportBounds>>(route('GetFilters'))),

  /** One page of the Donor List with the total of Funds Donated; `sortBy` `name` / `joined` / `events` / `amount`. */
  list: async (query: DonorReportQuery): Promise<ApiResult<ReportPage<DonorReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPage<DonorReportRow>>>(route('GetList'), { params: query })),

  /** The whole filtered Donor List as `DonorList.xlsx` (422 above the export cap). */
  export: async (filter: DonorReportFilter & ReportSortQuery): Promise<Blob> =>
    await httpClient.get<Blob>(route('Export'), { params: filter, responseType: 'blob' }),

  /** One page of the Top Donor List with the two totals; `sortBy` `name` / `funds` / `gifts`. */
  topDonors: async (query: DonorReportQuery): Promise<ApiResult<TopDonorPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TopDonorPage>>(route('GetTopDonors'), { params: query })),

  /** The whole Top Donor List as `TopDonorList.xlsx` (422 above the export cap). */
  exportTopDonors: async (query: ReportSortQuery): Promise<Blob> =>
    await httpClient.get<Blob>(route('ExportTopDonors'), { params: query, responseType: 'blob' }),
}
