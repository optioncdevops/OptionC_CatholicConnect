import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  JobAlertCreated, JobAlertDetail, JobAlertInput, JobAlertJobs, JobAlertJobsQuery, JobAlertPauseInput, JobAlertRow, JobAlertUpdateInput,
} from '../types/JobAlert.types'

const alert = (action: string) => apiPath('jobPortal', 'JobAlert', action)

/**
 * The job alerts of the signed-in Job Seeker (Job Portal API, `JobAlertController`, PHASE.md JP6 section 3; Job Seeker accounts only, the account is the
 * token's). Another account's alert answers 404. The jobs of an alert are only those the seeker may see now; reading them marks the alert's notices read.
 */
export const jobAlertService = {
  /** Every alert of the seeker (at most 10, newest first). */
  list: async (): Promise<ApiResult<JobAlertRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobAlertRow[]>>(alert('GetJobAlerts'))),

  detail: async (id: number): Promise<ApiResult<JobAlertDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobAlertDetail>>(alert('GetJobAlert'), { params: { id } })),

  add: async (input: JobAlertInput): Promise<ApiResult<JobAlertCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<JobAlertCreated>>(alert('AddJobAlert'), input)),

  update: async (input: JobAlertUpdateInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(alert('UpdateJobAlert'), input)),

  remove: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<number | null>>(alert('DeleteJobAlert'), { params: { id } })),

  /** Pauses (`isPaused` true) or resumes an alert. */
  setPaused: async (input: JobAlertPauseInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(alert('SetJobAlertPaused'), input)),

  /** One page of the jobs the alert has found that are visible now, newest sent first. */
  jobs: async (query: JobAlertJobsQuery): Promise<ApiResult<JobAlertJobs>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobAlertJobs>>(alert('GetJobAlertJobs'), { params: query })),
}
