import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { JobRoleCategory, JobRoleInput, JobRoleQuery, JobRoleRow, JobRoleUpdateInput } from '../types/JobRole.types'

const route = (action: string) => apiPath('institution', 'JobRole', action)

/**
 * Job Roles (Institution API, `JobRoleController`, feature 5, IN32): the institution's own positions. The list is paged, sorted (`name`, `category`, `displayOrder`,
 * `status`) and searched on the server (rule F-14); ids travel in the query string, a save is JSON. The institution is never sent: the API takes it from the token. Every
 * method returns an `ApiResult` with the API's message (rule F-11). The staff form's `JobRole/GetJobRoleOptions` is called by the staff module.
 */
export const jobRoleService = {
  list: async (query: JobRoleQuery): Promise<ApiResult<PagedResult<JobRoleRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<JobRoleRow>>>(route('GetJobRoles'), { params: query })),

  get: async (id: number): Promise<ApiResult<JobRoleRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobRoleRow>>(route('GetJobRoleById'), { params: { id } })),

  categories: async (): Promise<ApiResult<JobRoleCategory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobRoleCategory[]>>(route('GetJobRoleCategories'))),

  /** Adds a role; the answer's data is the new id (201). */
  create: async (input: JobRoleInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveJobRole'), input)),

  update: async (input: JobRoleUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateJobRole'), input)),

  /** Deletes a role; the API refuses a role held by current staff (deactivate it instead). */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteJobRole'), { params: { id } })),
}
