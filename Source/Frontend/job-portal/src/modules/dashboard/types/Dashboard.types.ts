import type { PagedResult } from '@app/api/unwrapEnvelope'

/** The account of the signed-in person as the dashboard reads it (the place fields of `AccountResult`, `Authentication/GetSession`). */
export interface DashboardAccount {
  accountId: number
  dioceseName: string | null
  vicariateName: string | null
  parishName: string | null
  organizationName: string | null
}

/** One fact of the account card (Diocese, Deanery, Parish, Organization). */
export interface DashboardFact {
  label: string
  value: string | null
}

//#region Poster
/** The unit's jobs by shown state (PHASE.md JP9 D9-3): Closed counts only the jobs closed in the last 30 days. */
export interface PosterJobCounts {
  draft: number
  scheduled: number
  open: number
  closedLast30Days: number
}

/** The count per status of the applications to the unit's Open and Scheduled jobs (D9-4), with Not Yet Viewed and the total. */
export interface PosterApplicantCounts {
  applied: number
  shortlisted: number
  selected: number
  notSelected: number
  withdrawn: number
  notViewed: number
  total: number
}

/** An Open job of the unit whose closing date is within 7 days (up to 5, soonest first). `closingDate` is a date. */
export interface ClosingSoonJob {
  jobId: number
  title: string
  hiringName: string
  closingDate: string
  applicantCount: number
  newCount: number
}

/** A Proposed or Accepted interview of the unit in the next 7 days (D9-5); `startsAt` is a UTC instant, `mode` 1 in person, 2 online, 3 phone, `status` 1 to 4. */
export interface PosterDashboardInterview {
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
}

/** The interviews of the coming week: the count, the count still waiting for a new time from the poster, and up to 10 rows. */
export interface PosterDashboardInterviews {
  count: number
  needNewTimeCount: number
  rows: PosterDashboardInterview[]
}

/** The unit's invitations (D9-8): shown Pending now and Applied in the last 30 days. */
export interface PosterInvitationCounts {
  pending: number
  appliedLast30Days: number
}

/** The answer of `Dashboard/GetPosterDashboard`. */
export interface PosterDashboard {
  unitName: string
  jobs: PosterJobCounts
  applicants: PosterApplicantCounts
  closingSoon: ClosingSoonJob[]
  interviews: PosterDashboardInterviews
  invitations: PosterInvitationCounts
}
//#endregion

//#region Seeker
/** The seeker's applications by status, the "I applied" on a website, the ones viewed by the employer and the total. */
export interface SeekerApplicationCounts {
  applied: number
  shortlisted: number
  selected: number
  notSelected: number
  withdrawn: number
  websiteApplied: number
  viewedByEmployer: number
  total: number
}

/** An interview of the seeker in the next 7 days; `startsAt` is a UTC instant. */
export interface SeekerDashboardInterview {
  interviewId: number
  applicationId: number
  jobTitle: string
  hiringName: string
  startsAt: string
  timeZoneId: string
  durationMinutes: number
  mode: number
  status: number
}

/** The seeker's interviews: the Proposed ones waiting for an answer and the rows of the next 7 days. */
export interface SeekerDashboardInterviews {
  awaitingAnswerCount: number
  rows: SeekerDashboardInterview[]
}

/** The profile completeness: the percent and the codes of the missing items (`headline`, `about`, `experience`, `education`, `skills`, `languages`, `resume`, `preferences`). */
export interface DashboardCompleteness {
  percent: number
  missing: string[]
}

/** The answer of `Dashboard/GetSeekerDashboard`. */
export interface SeekerDashboard {
  firstName: string
  openToWork: boolean
  isAdult: boolean
  newAlertJobs: number
  invitationsPending: number
  applications: SeekerApplicationCounts
  interviews: SeekerDashboardInterviews
  completeness: DashboardCompleteness
}

/** A job of Jobs for You as the dashboard shows it (the fields of the JP6 job card it uses; a small copy, not an import of `seeker/job-search`). */
export interface DashboardJobCard {
  id: number
  title: string
  hiringName: string
  location: string
  closingDate: string
  hasApplied: boolean
}

/** The answer of `JobSearch/GetJobsForYou` (JP6): one page of the ranked jobs and `hasSignals`, false when the seeker has no skill and no preference. */
export interface DashboardJobsForYou {
  hasSignals: boolean
  page: PagedResult<DashboardJobCard>
}

/** The query of `JobSearch/GetJobsForYou` the dashboard sends: page 1, size 5. */
export interface DashboardJobsForYouQuery {
  pageNumber: number
  pageSize: number
}

/** A missing item of the profile as the dashboard links it: its words and the page that completes it. */
export interface MissingProfileItem {
  code: string
  label: string
  to: string
}
//#endregion
