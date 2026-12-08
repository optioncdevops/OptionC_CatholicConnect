import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  ApplicantReportQuery, ApplicantReportRow, InterviewReportQuery, InterviewReportRow, JobReportQuery, JobReportRow, ReportJobOption, ReportJobQuery,
} from '../types/Report.types'

const route = (action: string) => apiPath('jobPortal', 'Report', action)

/**
 * The poster reports (Job Portal API, `ReportController`, poster accounts only; the unit is the token account's, PHASE.md JP9 D9-2): one server page of each
 * report and its Excel export of the same filter (the file as a `Blob`; a refused export, 422 or 429, carries the API's envelope, which `httpClient` reads
 * back into the error). A job filter outside the unit answers 404. The job picker reads the unit's jobs through `Job/GetMyJobs`.
 */
export const reportService = {
  /** The unit's jobs for the job picker (title search on the server). */
  jobs: async (query: ReportJobQuery): Promise<ApiResult<PagedResult<ReportJobOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ReportJobOption>>>(apiPath('jobPortal', 'Job', 'GetMyJobs'), { params: query })),

  /** One page of the Job Report. */
  jobReport: async (query: JobReportQuery): Promise<ApiResult<PagedResult<JobReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<JobReportRow>>>(route('GetJobReport'), { params: query })),

  /** The Job Report of the same filter as an Excel file. */
  exportJobReport: async (query: JobReportQuery): Promise<Blob> => await httpClient.get<Blob>(route('ExportJobReport'), { params: query, responseType: 'blob', skipRetry: true }),

  /** One page of the Applicant Report. */
  applicantReport: async (query: ApplicantReportQuery): Promise<ApiResult<PagedResult<ApplicantReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ApplicantReportRow>>>(route('GetApplicantReport'), { params: query })),

  /** The Applicant Report of the same filter as an Excel file. */
  exportApplicantReport: async (query: ApplicantReportQuery): Promise<Blob> =>
    await httpClient.get<Blob>(route('ExportApplicantReport'), { params: query, responseType: 'blob', skipRetry: true }),

  /** One page of the Interview Report. */
  interviewReport: async (query: InterviewReportQuery): Promise<ApiResult<PagedResult<InterviewReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InterviewReportRow>>>(route('GetInterviewReport'), { params: query })),

  /** The Interview Report of the same filter as an Excel file. */
  exportInterviewReport: async (query: InterviewReportQuery): Promise<Blob> =>
    await httpClient.get<Blob>(route('ExportInterviewReport'), { params: query, responseType: 'blob', skipRetry: true }),
}
