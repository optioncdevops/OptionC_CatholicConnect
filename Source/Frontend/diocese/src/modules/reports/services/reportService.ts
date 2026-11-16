import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  DirectoryAssociation,
  DirectoryCommunity,
  DirectoryMissionParish,
  DirectoryParish,
  InstituteMemberQuery,
  InstituteMemberReportRow,
  InstituteReportRow,
  InstitutionReportRow,
  PastorTransferReportQuery,
  PastorTransferReportRow,
  ReportParishOption,
} from '../types/Report.types'

const route = (action: string) => apiPath('diocese', 'Report', action)

/**
 * The general reports of the signed-in user's diocese (Diocese API, `ReportController`): every report is a read, paged, sorted and searched on the server (rule F-14), one endpoint
 * per tab. No file is written or returned: export is the CSV of the table over every page of the list, print is the browser's. The diocese comes from the token. Every method returns
 * an `ApiResult` with the API's message (rule F-11).
 */
export const reportService = {
  /** Directory, Parishes tab: name, code, city, state, phone, e-mail, vicariate and the pastors of each parish. */
  directoryParishes: async (query: PageQuery): Promise<ApiResult<PagedResult<DirectoryParish>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DirectoryParish>>>(route('GetDirectoryParishes'), { params: query })),

  /** Directory, Mission Parishes tab: name, code, main parish and city. */
  directoryMissionParishes: async (query: PageQuery): Promise<ApiResult<PagedResult<DirectoryMissionParish>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DirectoryMissionParish>>>(route('GetDirectoryMissionParishes'), { params: query })),

  /** Directory, Associations tab: the active associations with their office-bearers and active member count. */
  directoryAssociations: async (query: PageQuery): Promise<ApiResult<PagedResult<DirectoryAssociation>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DirectoryAssociation>>>(route('GetDirectoryAssociations'), { params: query })),

  /** Directory, Communities tab: the active communities with their president and active member count. */
  directoryCommunities: async (query: PageQuery): Promise<ApiResult<PagedResult<DirectoryCommunity>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DirectoryCommunity>>>(route('GetDirectoryCommunities'), { params: query })),

  /** Institute Report, Institutes tab: the institutes of the diocese with their member counts. */
  institutes: async (query: PageQuery): Promise<ApiResult<PagedResult<InstituteReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstituteReportRow>>>(route('GetInstituteReport'), { params: query })),

  /** Institute Report, Members tab: the pastors who belong to an institute; `instituteId` limits the list to one institute. */
  instituteMembers: async (query: InstituteMemberQuery): Promise<ApiResult<PagedResult<InstituteMemberReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstituteMemberReportRow>>>(route('GetInstituteMemberReport'), { params: query })),

  /** Institute Report, Institutions tab: the institutions of the diocese's parishes. */
  institutions: async (query: PageQuery): Promise<ApiResult<PagedResult<InstitutionReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionReportRow>>>(route('GetInstitutionReport'), { params: query })),

  /** Pastor Transfer report: the postings whose period overlaps the date range (both dates or neither), newest first; `parishId` limits the list to one parish. */
  pastorTransfers: async (query: PastorTransferReportQuery): Promise<ApiResult<PagedResult<PastorTransferReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PastorTransferReportRow>>>(route('GetPastorTransferReport'), { params: query })),

  /** The options of the Parish filter of the Pastor Transfer report: the diocese's main parishes (a bounded list, returned whole). */
  pastorTransferParishes: async (): Promise<ApiResult<ReportParishOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportParishOption[]>>(route('GetPastorTransferReportOptions'))),
}
