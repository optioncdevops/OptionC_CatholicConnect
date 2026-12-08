import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The tabs of Reports (kept in `location.state`). */
export type ReportTab = 'job' | 'applicant' | 'interview'

/** The route state of Reports: the open tab. */
export interface ReportsRouteState {
  tab?: ReportTab
}

/** The paging of every report query (`ReportQueryDTO : PagedQueryDTO`): page size up to 50, `sortBy` the report's own "1" to "4". */
interface ReportPageQuery {
  search?: string
  pageNumber: number
  pageSize: number
  sortBy: string
}

//#region Job Report
/** The query of `Report/GetJobReport` and `ExportJobReport` (`JobReportQueryDTO`, PHASE.md JP9 D9-9): `state` 1 to 4, `postedFrom` / `postedTo` dates `yyyy-MM-dd`. */
export interface JobReportQuery extends ReportPageQuery {
  state?: number
  postedFrom?: string
  postedTo?: string
}

/** A row of the Job Report (`JobReportRowResult`): `state` 1 Draft, 2 Scheduled, 3 Open, 4 Closed; `publishAt` a UTC instant (none for a Draft); `closingDate` a date. */
export interface JobReportRow {
  jobId: number
  title: string
  hiringName: string
  state: number
  publishAt: string | null
  closingDate: string
  openings: number
  applied: number
  shortlisted: number
  selected: number
  notSelected: number
  withdrawn: number
  total: number
  notViewed: number
  interviewCount: number
  invitationCount: number
  websiteClicks: number
  websiteApplied: number
}

/** The filters of the Job Report tab as the controls hold them (text; '' = all). */
export interface JobReportFilters {
  state: string
  postedFrom: string
  postedTo: string
  sortBy: string
}
//#endregion

//#region Applicant Report
/** The query of `Report/GetApplicantReport` and `ExportApplicantReport` (`ApplicantReportQueryDTO`): `status` 1 to 5, `appliedFrom` / `appliedTo` dates. */
export interface ApplicantReportQuery extends ReportPageQuery {
  jobId?: number
  status?: number
  appliedFrom?: string
  appliedTo?: string
  notQualified?: boolean
}

/** A row of the Applicant Report (`ApplicantReportRowResult`, no e-mail): times are UTC instants; `status` 1 to 5. */
export interface ApplicantReportRow {
  applicationId: number
  jobId: number
  jobTitle: string
  hiringName: string
  applicantName: string
  isUnderAge: boolean
  appliedAt: string
  status: number
  statusChangedAt: string
  firstViewedAt: string | null
  isNotQualified: boolean
  interviewCount: number
  nextInterviewAt: string | null
  fromInvitation: boolean
}

/** The filters of the Applicant Report tab ('' = all). */
export interface ApplicantReportFilters {
  jobId: string
  status: string
  appliedFrom: string
  appliedTo: string
  notQualified: string
  sortBy: string
}
//#endregion

//#region Interview Report
/** The query of `Report/GetInterviewReport` and `ExportInterviewReport` (`InterviewReportQueryDTO`): `startsFrom` / `startsTo` required, at most 366 days apart. */
export interface InterviewReportQuery extends ReportPageQuery {
  startsFrom: string
  startsTo: string
  jobId?: number
  status?: number
  mode?: number
}

/** A row of the Interview Report (`InterviewReportRowResult`): `mode` 1 in person, 2 online, 3 phone; `status` 1 to 4; times are UTC instants. */
export interface InterviewReportRow {
  interviewId: number
  applicationId: number
  jobId: number
  jobTitle: string
  applicantName: string
  isUnderAge: boolean
  startsAt: string
  timeZoneId: string
  durationMinutes: number
  mode: number
  status: number
  proposedByName: string
  proposedAt: string
  answeredAt: string | null
}

/** The filters of the Interview Report tab ('' = all; the dates are required). */
export interface InterviewReportFilters {
  startsFrom: string
  startsTo: string
  jobId: string
  status: string
  mode: string
  sortBy: string
}
//#endregion

/** A job of the unit as the job picker lists it (`Job/GetMyJobs` rows). */
export interface ReportJobOption {
  id: number
  title: string
}

/** The query of the job picker: a title search over the unit's jobs. */
export type ReportJobQuery = PageQuery
