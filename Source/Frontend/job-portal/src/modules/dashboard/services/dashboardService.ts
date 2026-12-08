import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardAccount, DashboardJobsForYou, DashboardJobsForYouQuery, PosterDashboard, SeekerDashboard } from '../types/Dashboard.types'

/**
 * The data of the Job Portal dashboard (Job Portal API, PHASE.md JP9 D9-1): the signed-in account, the poster's and the seeker's figures (`DashboardController`,
 * the account and role from the token, checked again by the API) and the seeker's Jobs For You (the existing JP6 action, D9-6).
 */
export const dashboardService = {
  /** The account of the stored token (`Authentication/GetSession`). */
  account: async (): Promise<ApiResult<DashboardAccount>> => unwrapEnvelope(await httpClient.get<ApiResponse<DashboardAccount>>(apiPath('jobPortal', 'Authentication', 'GetSession'))),

  /** The poster's dashboard: the unit's jobs, applicants, closing-soon jobs, interviews and invitations. */
  poster: async (): Promise<ApiResult<PosterDashboard>> => unwrapEnvelope(await httpClient.get<ApiResponse<PosterDashboard>>(apiPath('jobPortal', 'Dashboard', 'GetPosterDashboard'))),

  /** The seeker's dashboard: applications, interviews, invitations, alert jobs and the profile completeness. */
  seeker: async (): Promise<ApiResult<SeekerDashboard>> => unwrapEnvelope(await httpClient.get<ApiResponse<SeekerDashboard>>(apiPath('jobPortal', 'Dashboard', 'GetSeekerDashboard'))),

  /** The first jobs of Jobs For You (`JobSearch/GetJobsForYou`, page 1, size 5). */
  jobsForYou: async (query: DashboardJobsForYouQuery): Promise<ApiResult<DashboardJobsForYou>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardJobsForYou>>(apiPath('jobPortal', 'JobSearch', 'GetJobsForYou'), { params: query })),
}
