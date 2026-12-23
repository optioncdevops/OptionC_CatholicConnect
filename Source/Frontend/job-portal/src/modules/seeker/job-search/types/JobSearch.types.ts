import type { PagedResult } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup (`JobSearch/GetJobFilters`, the skills of a job). */
export interface JobLookup {
  id: number
  name: string
}

/** The options of the Find Jobs filters (`JobSearch/GetJobFilters`); `dioceses` holds only the live dioceses that have a job the seeker may see. */
export interface JobFilterOptions {
  categories: JobLookup[]
  employmentTypes: JobLookup[]
  workplaceTypes: JobLookup[]
  dioceses: JobLookup[]
}

/**
 * One job of a list (Find Jobs, Similar Jobs, the employer's jobs, Saved Jobs, Recently Viewed: `JobCard` of the contract). `hiringKind`: 1 diocese, 2 parish,
 * 3 school. The salary fields are null unless the job shows its salary; `salaryPer` 1 per hour, 2 per month, 3 per year. `postedAt` is a
 * UTC instant, `closingDate` a date.
 */
export interface JobCard {
  id: number
  title: string
  hiringName: string
  hiringKind: number
  categoryName: string
  employmentTypeName: string
  workplaceTypeName: string
  location: string
  salaryFrom: number | null
  salaryTo: number | null
  currencyCode: string | null
  salaryPer: number | null
  postedAt: string
  closingDate: string
  hasCover: boolean
  isSaved: boolean
  hasApplied: boolean
  /** The status of the seeker's application (1 Applied to 5 Withdrawn), null when there is none. */
  applicationStatus: number | null
}

/** A row of Saved Jobs: the job and when it was saved (UTC). */
export interface SavedJobCard extends JobCard {
  savedAt: string
}

/** A row of Recently Viewed: the job and when it was last opened (UTC). */
export interface ViewedJobCard extends JobCard {
  viewedAt: string
}

/**
 * The query of `JobSearch/FindJobs` (PHASE.md D4-2): the search (1 to 100 characters), the filters, the paging (at most 50 a page) and `sortBy` 1 newest,
 * 2 closing soon, 3 title A to Z. A filter left out is not applied.
 */
export interface JobSearchQuery {
  search?: string
  categoryId?: number
  employmentTypeIds?: number[]
  workplaceTypeIds?: number[]
  hiringKind?: number
  dioceseId?: number
  postedWithinDays?: number
  closingWithinDays?: number
  pageNumber: number
  pageSize: number
  sortBy: number
}

/** The query of a list paged on the server without other input (Saved Jobs, Recently Viewed). */
export interface JobPageQuery {
  pageNumber: number
  pageSize: number
}

/** The posting unit of the Employer page (`Employer` keys): `unitKind` 1 diocese, 2 parish, 3 organization. */
export interface EmployerKey {
  unitKind: number
  unitId: number
}

/** The query of `JobSearch/GetEmployerJobs`. */
export interface EmployerJobsQuery extends EmployerKey, JobPageQuery {}

/** The Employer page (`JobSearch/GetEmployer`, also the employer block of the job page): `about` is sanitised rich text. */
export interface EmployerProfile extends EmployerKey {
  name: string
  about: string | null
  website: string | null
  hasLogo: boolean
}

/** How a job takes applications (`apply` of the job page): `method` 1 in Job Portal, 2 on the employer's website; the modes 1 Required, 2 Optional, 3 Hidden. */
export interface JobApplyInfo {
  method: number
  resumeMode: number
  coverLetterMode: number
  questionCount: number
}

/**
 * The seeker's own state on the job (`mine` of the job page): saved, the Job Portal application (id and status 1 Applied to 5 Withdrawn, or null), and for a
 * job on the employer's website whether the link was opened and "I applied" was marked.
 */
export interface JobMine {
  isSaved: boolean
  applicationId: number | null
  applicationStatus: number | null
  externalClicked: boolean
  externalApplied: boolean
}

/**
 * The job page (`JobSearch/GetJobDetail`, PHASE.md D4-3): the job as posted (the five description parts are sanitised rich text), the employer, the number of
 * applicants, up to four similar jobs, how to apply and the seeker's own state. Reading it records Recently Viewed.
 */
export interface JobPageDetail {
  id: number
  title: string
  hiringKind: number
  hiringName: string
  curiaOffice: string | null
  categoryName: string
  employmentTypeName: string
  openings: number
  aboutRole: string
  responsibilities: string | null
  requiredQualifications: string | null
  preferredQualifications: string | null
  benefits: string | null
  experienceLevelName: string | null
  educationLevelName: string | null
  skills: JobLookup[]
  languages: string[]
  requirements: string[]
  workplaceTypeName: string
  location: string
  salaryFrom: number | null
  salaryTo: number | null
  currencyCode: string | null
  salaryPer: number | null
  startDate: string | null
  closingDate: string
  postedAt: string
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  hasCover: boolean
  descriptionFileTitle: string | null
  employer: EmployerProfile
  applicantCount: number
  similarJobs: JobCard[]
  apply: JobApplyInfo
  mine: JobMine
  /** True when the job is shown only to people in certain groups (JP8 D8-12; the groups and places themselves are never sent): the page tells the seeker before Apply. */
  limitedToGroups: boolean
}

/** The answer of `Application/OpenExternalLink`: the `https` address of the employer's application page. */
export interface ExternalLinkAnswer {
  url: string
}

/** The JSON body of `Application/MarkExternalApplied`: set (`true`) or clear "I applied". */
export interface MarkExternalAppliedInput {
  jobId: number
  applied: boolean
}

/** The filters of Find Jobs beside the table state, as the controls keep them (`''` = no filter). */
export interface JobSearchFilters {
  categoryId: string
  employmentTypeIds: string[]
  workplaceTypeIds: string[]
  hiringKind: string
  dioceseId: string
  postedWithinDays: string
  closingSoon: boolean
  sortBy: string
}

/** A fact of the job page: a label and its display text. */
export interface JobPageFact {
  key: string
  label: string
  value: string
}

/**
 * Why a job is on Jobs for You (`reasons` of `JobSearch/GetJobsForYou`, PHASE.md JP6 D6-11): `skillMatches` the seeker's skills the job asks for (at most 5
 * counted), `employmentType` / `workplaceType` the job's type is in the preferences, `place` 0 none, 1 own parish, 2 own school, 3 own diocese, 4 a place
 * the seeker would work, `isNew` posted in the last 7 days.
 */
export interface JobForYouReasons {
  skillMatches: number
  employmentType: boolean
  workplaceType: boolean
  place: number
  isNew: boolean
}

/** A row of Jobs for You: the job card and why it is shown. */
export interface JobForYouCard extends JobCard {
  reasons: JobForYouReasons
}

/**
 * The answer of `JobSearch/GetJobsForYou`: one page of the ranked jobs (the order is the ranking) and `hasSignals`, false when the seeker has no skill and no
 * preference (the page is then empty and invites them to My Profile and Job Preferences).
 */
export interface JobsForYouAnswer {
  hasSignals: boolean
  page: PagedResult<JobForYouCard>
}

/** A chip of the Why You See This line: a stable key and its Title Case words. */
export interface JobReasonChip {
  key: string
  label: string
}
