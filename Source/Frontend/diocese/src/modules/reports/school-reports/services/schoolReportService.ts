import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AdHocResultsQuery, AdHocType, LegacyAdHocPage, LegacyAdHocResults, SaveAdHocReportInput } from '../types/AdHocReport.types'
import type {
  LegacyExcelFile,
  LegacyGenericReportPage,
  LegacyReportListPage,
  LegacySchoolDaysPage,
  LegacySchoolFilterPage,
  LegacyStaffListPage,
  ReportDataAction,
  ReportFileAction,
  ReportParams,
  SchoolDaysApprovalInput,
} from '../types/SchoolReport.types'

/** A legacy report route through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/Reports/{Action}`). */
const route = (action: string) => apiPath('diocese', 'Legacy/Reports', action)

/**
 * The time a report call may take: the legacy API builds every report and every file whole in memory (no paging, Inventory H), and a
 * diocese-wide export can take minutes, far beyond the client's default.
 */
const REPORT_TIMEOUT_MS = 300_000

/** The legacy results action of each ad hoc type. */
const AD_HOC_RESULTS_ACTION: Record<AdHocType, string> = {
  student: 'GetAdHocStudentResultsPage',
  parent: 'GetAdHocParentResultsPage',
  staff: 'GetAdHocStaffResultsPage',
  school: 'GetAdHocSchoolResultsPage',
}

/** A legacy GET; an XML answer with nothing in it comes as HTTP 204 with no body, which is turned into `null` data. */
const read = async <T>(action: string, params?: Record<string, string | number>, timeout?: number): Promise<ApiResult<T | null>> => {
  // A call with its own long timeout is a report build or an export: a second try would only double the wait, so it is not retried.
  const body = await httpClient.get<ApiResponse<T | null> | undefined>(route(action), { params, timeout, skipRetry: timeout !== undefined })
  return body ? unwrapEnvelope(body) : { data: null, statusCode: 204, statusMessage: '' }
}

/**
 * The School Reports pages' calls to the legacy school system (menu "School Reports", feature 58). The Diocese API adds the diocese and
 * the legacy user itself, so this service never sends `dioceseId` or `siteLoginId`; it also checks the right of the feature (Read/Write
 * for a POST or a DELETE). The legacy API cannot page, sort or search: every list comes whole. Every method returns an `ApiResult` with
 * the API's message (rule F-11); the answers are read into the pages' types in `utils/`.
 */
export const schoolReportService = {
  /** The report catalogue: categories, standard reports and the ad hoc reports the caller may see (legacy `GetReportListPage`, `-1` = every category). */
  catalogue: (categoryId: number): Promise<ApiResult<LegacyReportListPage | null>> => read<LegacyReportListPage>('GetReportListPage', { categoryId }),

  /** The shared filter lists: schools, schools and groups, grade levels, years (legacy `GetGenericReportPage`). */
  filterOptions: (): Promise<ApiResult<LegacyGenericReportPage | null>> => read<LegacyGenericReportPage>('GetGenericReportPage'),

  /** The terms and grade levels of one school (legacy `GetSchoolFilterAjaxPage`). */
  schoolFilters: (schoolId: number): Promise<ApiResult<LegacySchoolFilterPage | null>> => read<LegacySchoolFilterPage>('GetSchoolFilterAjaxPage', { schoolId }),

  /** The staff of one school (legacy `GetStaffListPage`). */
  staffList: (schoolId: number): Promise<ApiResult<LegacyStaffListPage | null>> => read<LegacyStaffListPage>('GetStaffListPage', { schoolId }),

  /** The data of one report call (tabular, multi-table or XML; the report definition names the action and its query). */
  reportData: (action: ReportDataAction, params: ReportParams): Promise<ApiResult<unknown>> => read<unknown>(action, params, REPORT_TIMEOUT_MS),

  /** The Excel file of a report, base64 inside the JSON envelope (the report definition names the action and its query). */
  reportFile: (action: ReportFileAction, params: ReportParams): Promise<ApiResult<LegacyExcelFile | null>> => read<LegacyExcelFile>(action, params, REPORT_TIMEOUT_MS),

  /** The schools with their instruction and professional days and approval, and the approval statuses (legacy `GetSchoolDaysReportPage`). */
  schoolDays: (): Promise<ApiResult<LegacySchoolDaysPage | null>> => read<LegacySchoolDaysPage>('GetSchoolDaysReportPage'),

  /** Approves or rejects the school days of a school's current year (legacy `POST UpdateSchoolDaysApprovalStatus`: the values in the query, no body). */
  updateSchoolDaysApproval: async (input: SchoolDaysApprovalInput): Promise<ApiResult<unknown>> => {
    const answer = unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(route('UpdateSchoolDaysApprovalStatus'), undefined, { params: { schoolId: input.schoolId, statusId: input.statusId, reason: input.reason } }))
    // The legacy API's own text is not the standard one: a pass-through call has no Diocese message, so the standard text is set here.
    return { ...answer, statusMessage: 'Updated Successfully.' }
  },

  /** An ad hoc report's definition and the option lists of its type (legacy `GetAdHocPage`; `reportId` 0 for a new report, `typeId` 1 to 4). */
  adHocPage: (reportId: number, typeId: number): Promise<ApiResult<LegacyAdHocPage | null>> => read<LegacyAdHocPage>('GetAdHocPage', { reportId, type: typeId }),

  /** The rows of an ad hoc report of one type (legacy `GetAdHoc{Student|Parent|Staff|School}ResultsPage`). */
  adHocResults: (type: AdHocType, query: AdHocResultsQuery): Promise<ApiResult<LegacyAdHocResults | null>> => read<LegacyAdHocResults>(AD_HOC_RESULTS_ACTION[type], query, REPORT_TIMEOUT_MS),

  /** Adds (`adHocReportId` 0) or updates an ad hoc report; the data is the report's id, `0` when the legacy API refused it. */
  saveAdHocReport: async (input: SaveAdHocReportInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveAdHocReport'), input)),

  /** Deletes an ad hoc report (a soft delete in the legacy system). */
  deleteAdHocReport: async (adHocReportId: number): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<unknown>>(route('DeleteAdHocReport'), { params: { adHocReportId } })),
}
