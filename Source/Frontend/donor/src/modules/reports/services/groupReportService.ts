import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { GroupReportFilter, GroupReportGroup, GroupReportRow, ReportSortQuery } from '../types/Report.types'

const route = (action: string) => apiPath('donor', 'GroupReport', action)

/** The Donor Groups report of the Donor API (`GroupReportController`, Admin, phase 6 slice C): the picker, the paged list and the export. */
export const groupReportService = {
  /** The organisation's not-deleted, not-OptionC groups, by name (the Group picker), returned whole. */
  groups: async (): Promise<ApiResult<GroupReportGroup[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<GroupReportGroup[]>>(route('GetGroups'))),

  /** One page of the groups, Family Groups first; `sortBy` `name` / `active` / `inactive`; search a group name prefix. */
  list: async (query: PageQuery & GroupReportFilter): Promise<ApiResult<PagedResult<GroupReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<GroupReportRow>>>(route('GetList'), { params: query })),

  /** The whole filtered list as `DonorGroups.xlsx`. */
  export: async (filter: GroupReportFilter & ReportSortQuery): Promise<Blob> =>
    await httpClient.get<Blob>(route('Export'), { params: filter, responseType: 'blob' }),
}
