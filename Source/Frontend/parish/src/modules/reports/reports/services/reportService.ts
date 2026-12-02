import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath, apiServiceRoot } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import { useSession } from '@app/stores/sessionStore'
import { withoutTrailingSlash } from '@app/utilities/valueConvert'
import type {
  BaptismReportRow,
  CertificateTemplateOption,
  ConfirmationReportRow,
  DirectoryEntry,
  DirectoryFamily,
  DirectoryFilter,
  DirectoryQuery,
  EucharistReportRow,
  FamilyStatistics,
  FamilyStatisticsFilter,
  FamilyStatisticsMonth,
  FamilyStatisticsOptions,
  FuneralReportRow,
  MailingLabel,
  MailingLabelQuery,
  MassRequestReportFilter,
  MassRequestReportQuery,
  MassRequestReportRow,
  MatrimonyReportRow,
  MemberListReportRow,
  MemberNoteReportRow,
  MemberReportRow,
  MinistryKind,
  MinistryMemberReportFilter,
  MinistryMemberReportQuery,
  MinistryMemberReportRow,
  MinistryReportFilter,
  MinistryReportQuery,
  MinistryReportRow,
  ParishMemberReportFilter,
  ParishMemberReportQuery,
  ReportOption,
  ReportPrint,
  ReportRangeFilter,
  ReportRangeQuery,
} from '../types/Report.types'

const memberRoute = (action: string) => apiPath('parish', 'MemberReport', action)
const directoryRoute = (action: string) => apiPath('parish', 'DirectoryReport', action)
const parishReportRoute = (action: string) => apiPath('parish', 'ParishReport', action)
const sacramentRoute = (action: string) => apiPath('parish', 'SacramentReport', action)
const mailingLabelRoute = (action: string) => apiPath('parish', 'MailingLabel', action)
const massRequestRoute = (action: string) => apiPath('parish', 'MassRequestReport', action)

/**
 * The member reports (Parish API, `MemberReportController`: features 72 Birthday Report, 74 Member Statistics, 96 Parish Member, 77 Member Notes) and the
 * member directory (`DirectoryReportController`, feature 76), the family statistics, the ministry members and the parish ministries (`ParishReportController`,
 * features 73, 95, 97), the sacramental reports (`SacramentReportController`, features 79 to 83) and the mailing labels (`MailingLabelController`, feature 71). A Get answers one page bound on the server; a Print answers every row (at most 2,000) with the
 * parish letterhead; an Export answers the `.xlsx` file (at most 20,000 rows; a refusal carries the API's message). The parish is never sent: the API takes it
 * from the token. Every JSON method returns an `ApiResult` with the API's message (rule F-11); an export returns the file.
 */
export const reportService = {
  birthdays: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<MemberReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MemberReportRow>>>(memberRoute('GetBirthdays'), { params: query })),

  printBirthdays: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<MemberReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MemberReportRow>>>(memberRoute('PrintBirthdays'), { params: filter })),

  exportBirthdays: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(memberRoute('ExportBirthdays'), { params: filter, responseType: 'blob' }),

  registeredMembers: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<MemberListReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MemberListReportRow>>>(memberRoute('GetRegisteredMembers'), { params: query })),

  printRegisteredMembers: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<MemberListReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MemberListReportRow>>>(memberRoute('PrintRegisteredMembers'), { params: filter })),

  exportRegisteredMembers: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(memberRoute('ExportRegisteredMembers'), { params: filter, responseType: 'blob' }),

  parishMembers: async (query: ParishMemberReportQuery): Promise<ApiResult<PagedResult<MemberListReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MemberListReportRow>>>(memberRoute('GetParishMembers'), { params: query })),

  printParishMembers: async (filter: ParishMemberReportFilter): Promise<ApiResult<ReportPrint<MemberListReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MemberListReportRow>>>(memberRoute('PrintParishMembers'), { params: filter })),

  exportParishMembers: async (filter: ParishMemberReportFilter): Promise<Blob> =>
    await httpClient.get<Blob>(memberRoute('ExportParishMembers'), { params: filter, responseType: 'blob' }),

  memberNotes: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<MemberNoteReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MemberNoteReportRow>>>(memberRoute('GetMemberNotes'), { params: query })),

  printMemberNotes: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<MemberNoteReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MemberNoteReportRow>>>(memberRoute('PrintMemberNotes'), { params: filter })),

  exportMemberNotes: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(memberRoute('ExportMemberNotes'), { params: filter, responseType: 'blob' }),

  directory: async (query: DirectoryQuery): Promise<ApiResult<PagedResult<DirectoryEntry>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DirectoryEntry>>>(directoryRoute('GetDirectory'), { params: query })),

  printDirectory: async (filter: DirectoryFilter): Promise<ApiResult<ReportPrint<DirectoryEntry>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<DirectoryEntry>>>(directoryRoute('PrintDirectory'), { params: filter })),

  exportDirectory: async (filter: DirectoryFilter): Promise<Blob> =>
    await httpClient.get<Blob>(directoryRoute('ExportDirectory'), { params: filter, responseType: 'blob' }),

  directoryFamily: async (id: number): Promise<ApiResult<DirectoryFamily>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DirectoryFamily>>(directoryRoute('GetDirectoryFamily'), { params: { id } })),

  familyStatisticsOptions: async (): Promise<ApiResult<FamilyStatisticsOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyStatisticsOptions>>(parishReportRoute('GetFamilyStatisticsOptions'))),

  familyStatistics: async (filter: FamilyStatisticsFilter): Promise<ApiResult<FamilyStatistics>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyStatistics>>(parishReportRoute('GetFamilyStatistics'), { params: filter })),

  printFamilyStatistics: async (filter: FamilyStatisticsFilter): Promise<ApiResult<ReportPrint<FamilyStatisticsMonth>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<FamilyStatisticsMonth>>>(parishReportRoute('PrintFamilyStatistics'), { params: filter })),

  exportFamilyStatistics: async (filter: FamilyStatisticsFilter): Promise<Blob> =>
    await httpClient.get<Blob>(parishReportRoute('ExportFamilyStatistics'), { params: filter, responseType: 'blob' }),

  ministryOptions: async (kind: MinistryKind): Promise<ApiResult<ReportOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportOption[]>>(parishReportRoute('GetMinistryOptions'), { params: { kind } })),

  ministryMembers: async (query: MinistryMemberReportQuery): Promise<ApiResult<PagedResult<MinistryMemberReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryMemberReportRow>>>(parishReportRoute('GetMinistryMembers'), { params: query })),

  printMinistryMembers: async (filter: MinistryMemberReportFilter): Promise<ApiResult<ReportPrint<MinistryMemberReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MinistryMemberReportRow>>>(parishReportRoute('PrintMinistryMembers'), { params: filter })),

  exportMinistryMembers: async (filter: MinistryMemberReportFilter): Promise<Blob> =>
    await httpClient.get<Blob>(parishReportRoute('ExportMinistryMembers'), { params: filter, responseType: 'blob' }),

  ministries: async (query: MinistryReportQuery): Promise<ApiResult<PagedResult<MinistryReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryReportRow>>>(parishReportRoute('GetMinistries'), { params: query })),

  printMinistries: async (filter: MinistryReportFilter): Promise<ApiResult<ReportPrint<MinistryReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MinistryReportRow>>>(parishReportRoute('PrintMinistries'), { params: filter })),

  exportMinistries: async (filter: MinistryReportFilter): Promise<Blob> =>
    await httpClient.get<Blob>(parishReportRoute('ExportMinistries'), { params: filter, responseType: 'blob' }),

  baptisms: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<BaptismReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BaptismReportRow>>>(sacramentRoute('GetBaptismReport'), { params: query })),

  printBaptismReport: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<BaptismReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<BaptismReportRow>>>(sacramentRoute('PrintBaptismReport'), { params: filter })),

  exportBaptismReport: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(sacramentRoute('ExportBaptismReport'), { params: filter, responseType: 'blob' }),

  eucharists: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<EucharistReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EucharistReportRow>>>(sacramentRoute('GetEucharistReport'), { params: query })),

  printEucharistReport: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<EucharistReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<EucharistReportRow>>>(sacramentRoute('PrintEucharistReport'), { params: filter })),

  exportEucharistReport: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(sacramentRoute('ExportEucharistReport'), { params: filter, responseType: 'blob' }),

  confirmations: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<ConfirmationReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ConfirmationReportRow>>>(sacramentRoute('GetConfirmationReport'), { params: query })),

  printConfirmationReport: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<ConfirmationReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<ConfirmationReportRow>>>(sacramentRoute('PrintConfirmationReport'), { params: filter })),

  exportConfirmationReport: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(sacramentRoute('ExportConfirmationReport'), { params: filter, responseType: 'blob' }),

  matrimonies: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<MatrimonyReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MatrimonyReportRow>>>(sacramentRoute('GetMatrimonyReport'), { params: query })),

  printMatrimonyReport: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<MatrimonyReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MatrimonyReportRow>>>(sacramentRoute('PrintMatrimonyReport'), { params: filter })),

  exportMatrimonyReport: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(sacramentRoute('ExportMatrimonyReport'), { params: filter, responseType: 'blob' }),

  funerals: async (query: ReportRangeQuery): Promise<ApiResult<PagedResult<FuneralReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FuneralReportRow>>>(sacramentRoute('GetFuneralReport'), { params: query })),

  printFuneralReport: async (filter: ReportRangeFilter): Promise<ApiResult<ReportPrint<FuneralReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<FuneralReportRow>>>(sacramentRoute('PrintFuneralReport'), { params: filter })),

  exportFuneralReport: async (filter: ReportRangeFilter): Promise<Blob> =>
    await httpClient.get<Blob>(sacramentRoute('ExportFuneralReport'), { params: filter, responseType: 'blob' }),

  mailingLabels: async (query: MailingLabelQuery): Promise<ApiResult<MailingLabel[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MailingLabel[]>>(mailingLabelRoute('GetMailingLabels'), { params: query })),

  /** One page of the Mass Request Report (`MassRequestReportController`, feature 75): the requests of the parish by request date and status. */
  massRequests: async (query: MassRequestReportQuery): Promise<ApiResult<PagedResult<MassRequestReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MassRequestReportRow>>>(massRequestRoute('GetMassRequestReport'), { params: query })),

  printMassRequests: async (filter: MassRequestReportFilter): Promise<ApiResult<ReportPrint<MassRequestReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportPrint<MassRequestReportRow>>>(massRequestRoute('PrintMassRequestReport'), { params: filter })),

  exportMassRequests: async (filter: MassRequestReportFilter): Promise<Blob> =>
    await httpClient.get<Blob>(massRequestRoute('ExportMassRequestReport'), { params: filter, responseType: 'blob' }),

  /** The templates each sacrament certificate can be printed with and the parish's default (Parish API `CertificateTemplate/GetCertificateTemplateOptions`, any signed-in user), for the certificate pages. */
  certificateTemplateOptions: async (): Promise<ApiResult<CertificateTemplateOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateTemplateOption[]>>(apiPath('parish', 'CertificateTemplate', 'GetCertificateTemplateOptions'))),
}

/**
 * The Report API behind the gateway (`{VITE_API_BASE_URL}/report/`): the DevExpress report viewer of the Baptism Certificate adds its endpoint `DXXRDV`
 * and sends its own requests (they do not go through httpClient), so the certificate page gives it this address and `reportViewerAuthorization`.
 */
export const reportViewerHost = (): string => `${withoutTrailingSlash(env.apiBaseUrl)}${apiServiceRoot('report')}`

/** The Authorization header value of the signed-in user for the viewer's requests, read at each request; `undefined` when signed out. */
export const reportViewerAuthorization = (): string | undefined => {
  const { token } = useSession.getState()
  return token ? `Bearer ${token}` : undefined
}
