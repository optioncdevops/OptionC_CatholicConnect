import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FormTemplateDetail, FormTemplateInput, FormTemplateRow, FormTemplateUpdateInput } from '../types/FormTemplate.types'

const route = (action: string) => apiPath('jobPortal', 'FormTemplate', action)

/**
 * The form templates of the poster's unit (Job Portal API, `FormTemplateController`, poster accounts only; the unit is the token account's): the list paged,
 * searched (name) and sorted (Name, UpdatedAt) on the server, one template, add, change and delete (soft delete).
 */
export const formTemplateService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<FormTemplateRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FormTemplateRow>>>(route('GetFormTemplates'), { params: query })),

  get: async (id: number): Promise<ApiResult<FormTemplateDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FormTemplateDetail>>(route('GetFormTemplate'), { params: { id } })),

  /** Adds a template; the answer's data is the new id (201). */
  create: async (input: FormTemplateInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveFormTemplate'), input)),

  update: async (input: FormTemplateUpdateInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('UpdateFormTemplate'), input)),

  remove: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<number | null>>(route('DeleteFormTemplate'), { params: { id } })),
}
