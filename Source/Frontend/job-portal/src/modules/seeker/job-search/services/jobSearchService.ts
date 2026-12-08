import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  EmployerJobsQuery, EmployerKey, EmployerProfile, ExternalLinkAnswer, JobCard, JobFilterOptions, JobPageDetail, JobPageQuery, JobSearchQuery, JobsForYouAnswer, MarkExternalAppliedInput,
  SavedJobCard, ViewedJobCard,
} from '../types/JobSearch.types'

const search = (action: string) => apiPath('jobPortal', 'JobSearch', action)
const saved = (action: string) => apiPath('jobPortal', 'SavedJob', action)
const application = (action: string) => apiPath('jobPortal', 'Application', action)

/** Lists are sent as the same name repeated (`employmentTypeIds=1&employmentTypeIds=2`), the form ASP.NET Core binds. */
const REPEATED_PARAMS = { indexes: null }

/**
 * Finding jobs for the signed-in Job Seeker (Job Portal API, `JobSearchController`, `SavedJobController` and the external-apply actions of
 * `ApplicationController`; Job Seeker accounts only, the account is the token's). Every job read goes through the visibility rule on the server: a job the
 * seeker may not see answers 404. Pictures and the description file come back as `Blob`.
 */
export const jobSearchService = {
  filters: async (): Promise<ApiResult<JobFilterOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobFilterOptions>>(search('GetJobFilters'))),

  /** One page of the jobs the seeker may see that match the search and filters. */
  find: async (query: JobSearchQuery): Promise<ApiResult<PagedResult<JobCard>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<JobCard>>>(search('FindJobs'), { params: query, paramsSerializer: REPEATED_PARAMS })),

  /** One page of Jobs for You (PHASE.md JP6 D6-11): the visible jobs ranked by the seeker's skills, preferences and places, each with its reasons. */
  jobsForYou: async (query: JobPageQuery): Promise<ApiResult<JobsForYouAnswer>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobsForYouAnswer>>(search('GetJobsForYou'), { params: query })),

  /** The job page; reading it records Recently Viewed. */
  detail: async (id: number): Promise<ApiResult<JobPageDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobPageDetail>>(search('GetJobDetail'), { params: { id } })),

  /** The cover photo of a job. */
  cover: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(search('GetJobCover'), { params: { id }, responseType: 'blob' }),

  /** The job-description PDF of a job. */
  descriptionFile: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(search('GetJobDescriptionFile'), { params: { id }, responseType: 'blob' }),

  employer: async (key: EmployerKey): Promise<ApiResult<EmployerProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EmployerProfile>>(search('GetEmployer'), { params: key })),

  /** One page of the employer's jobs the seeker may see, newest first. */
  employerJobs: async (query: EmployerJobsQuery): Promise<ApiResult<PagedResult<JobCard>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<JobCard>>>(search('GetEmployerJobs'), { params: query })),

  /** The logo of an employer. */
  employerLogo: async (key: EmployerKey): Promise<Blob> =>
    await httpClient.get<Blob>(search('GetEmployerLogo'), { params: key, responseType: 'blob' }),

  save: async (jobId: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(saved('SaveJob'), undefined, { params: { jobId } })),

  unsave: async (jobId: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<number | null>>(saved('UnsaveJob'), { params: { jobId } })),

  savedJobs: async (query: JobPageQuery): Promise<ApiResult<PagedResult<SavedJobCard>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SavedJobCard>>>(saved('GetSavedJobs'), { params: query })),

  recentlyViewed: async (query: JobPageQuery): Promise<ApiResult<PagedResult<ViewedJobCard>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ViewedJobCard>>>(saved('GetRecentlyViewed'), { params: query })),

  /** Records the click on Apply On Website and answers the employer's link. */
  openExternalLink: async (jobId: number): Promise<ApiResult<ExternalLinkAnswer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ExternalLinkAnswer>>(application('OpenExternalLink'), undefined, { params: { jobId } })),

  /** Sets or clears "I applied" (409 before the link was opened). */
  markExternalApplied: async (input: MarkExternalAppliedInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(application('MarkExternalApplied'), input)),
}
