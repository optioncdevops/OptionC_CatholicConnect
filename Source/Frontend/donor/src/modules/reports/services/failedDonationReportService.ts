import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FailedReportFilter, FailedReportRow, ReportPage, ReportSortQuery } from '../types/Report.types'

const route = (action: string) => apiPath('donor', 'FailedDonationReport', action)

/**
 * The Admin Failed Donations report of the Donor API (`FailedDonationReportController`, phase 6 slice C): Online Donations (completed, not
 * Funded, not Pending) or Check Donations (rejected cheques), paged on the server with the grand total, and the Excel export.
 */
export const failedDonationReportService = {
  /** One page of a tab; `sortBy` `date` (default, newest first) / `donor` / `amount`; search a donor name prefix. */
  list: async (query: PageQuery & FailedReportFilter): Promise<ApiResult<ReportPage<FailedReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPage<FailedReportRow>>>(route('GetList'), { params: query })),

  /** The whole filtered tab as `FailedDonations.xlsx`. */
  export: async (filter: FailedReportFilter & ReportSortQuery): Promise<Blob> =>
    await httpClient.get<Blob>(route('Export'), { params: filter, responseType: 'blob' }),
}
