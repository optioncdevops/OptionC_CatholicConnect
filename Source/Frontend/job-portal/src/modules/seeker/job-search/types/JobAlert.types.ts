import type { PagedResult } from '@app/api/unwrapEnvelope'
import type { JobCard } from './JobSearch.types'

/**
 * The filters of an alert as the list shows them (`summary` of `JobAlert/GetJobAlerts`, PHASE.md JP6 D6-2): the names of the chosen lookups, `null` or an
 * empty list when a filter is not set; `hiringKind` 1 diocese, 2 parish, 3 organization, 4 institution.
 */
export interface JobAlertSummary {
  search: string | null
  categoryName: string | null
  employmentTypeNames: string[]
  workplaceTypeNames: string[]
  hiringKind: number | null
  dioceseName: string | null
}

/**
 * One alert of the list (`JobAlert/GetJobAlerts`, at most 10, newest first). `frequency` 1 Daily, 2 Weekly; `pausedBySystem` when the run failed five times
 * in a row (D6-9); `lastRunAt` / `nextRunAt` UTC instants; `unreadCount` the new jobs of its unread notice.
 */
export interface JobAlertRow {
  id: number
  name: string
  frequency: number
  isPaused: boolean
  pausedBySystem: boolean
  summary: JobAlertSummary
  lastRunAt: string | null
  nextRunAt: string | null
  unreadCount: number
}

/** One alert to edit (`JobAlert/GetJobAlert`): the filters as ids, `null` or an empty list when not set. */
export interface JobAlertDetail {
  id: number
  name: string
  frequency: number
  isPaused: boolean
  search: string | null
  categoryId: number | null
  employmentTypeIds: number[]
  workplaceTypeIds: number[]
  hiringKind: number | null
  dioceseId: number | null
}

/** The body of `JobAlert/AddJobAlert` (`JobAlertDTO`); a filter not set is `null` or an empty list. */
export interface JobAlertInput {
  name: string
  frequency: number
  search: string | null
  categoryId: number | null
  employmentTypeIds: number[]
  workplaceTypeIds: number[]
  hiringKind: number | null
  dioceseId: number | null
}

/** The body of `JobAlert/UpdateJobAlert`: the alert's id and its new values. */
export interface JobAlertUpdateInput extends JobAlertInput {
  id: number
}

/** The answer of `JobAlert/AddJobAlert`: the new alert's id. */
export interface JobAlertCreated {
  id: number
}

/** The body of `JobAlert/SetJobAlertPaused` (`JobAlertPauseDTO`): pause (`true`) or resume. */
export interface JobAlertPauseInput {
  id: number
  isPaused: boolean
}

/** The query of `JobAlert/GetJobAlertJobs` (`JobAlertJobsQueryDTO`): the alert and the paging (at most 50 a page). */
export interface JobAlertJobsQuery {
  id: number
  pageNumber: number
  pageSize: number
}

/** A job an alert has found: the job card and when the alert sent it (UTC). */
export interface AlertJobCard extends JobCard {
  sentAt: string
}

/** The answer of `JobAlert/GetJobAlertJobs`: the alert's id and name and one page of the jobs it found that are visible now, newest sent first. */
export interface JobAlertJobs {
  alert: { id: number; name: string }
  page: PagedResult<AlertJobCard>
}

/** The alert form as the controls keep it (`''` = no filter). */
export interface JobAlertFormValues {
  name: string
  frequency: string
  search: string
  categoryId: string
  employmentTypeIds: string[]
  workplaceTypeIds: string[]
  hiringKind: string
  dioceseId: string
}

/** The filters Find Jobs is opened with (`location.state` of `/jobs`, from Show In Find Jobs): the alert's search and filters, `null` / empty when not set. */
export interface FindJobsStartState {
  search: string | null
  categoryId: number | null
  employmentTypeIds: number[]
  workplaceTypeIds: number[]
  hiringKind: number | null
  dioceseId: number | null
}
