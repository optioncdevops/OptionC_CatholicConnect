import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DonationReportRow, ReportPage, ReportSortQuery } from '../types/Report.types'

const route = (action: string) => apiPath('donor', 'DonationReport', action)

/** The four donation reports, by their action names. */
export type DonationReportAction = 'EventBased' | 'OrganizationBased' | 'Family' | 'Individual'

/**
 * The donation reports of the Donor API (`DonationReportController`, Admin, phase 6 slice B): Event Based, Organization Based, Donation By
 * Family and Donation By Individuals, each a paged list with its grand total (`Get{Report}`) and an Excel export of the whole filter
 * (`Export{Report}`). The organisation comes from the token; an id of another organisation answers 404. Lists return an `ApiResult` (rule
 * F-11), exports the file itself.
 */
export const donationReportService = {
  /** One page of a report; Event Based and Organization Based come sorted by their groups (with `eventTotal` / `categoryTotal` / `groupTotal`). */
  list: async (report: DonationReportAction, query: PageQuery & object): Promise<ApiResult<ReportPage<DonationReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPage<DonationReportRow>>>(route(`Get${report}`), { params: query })),

  /** The whole filtered report as an Excel workbook. */
  export: async (report: DonationReportAction, filter: ReportSortQuery & object): Promise<Blob> =>
    await httpClient.get<Blob>(route(`Export${report}`), { params: filter, responseType: 'blob' }),
}
