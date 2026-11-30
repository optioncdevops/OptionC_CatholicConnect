import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { Vicariate, VicariateImportCommitResult, VicariateImportResult, VicariateInput, VicariateOptions, VicariateParish, VicariateParishInput, VicariateParishOption, VicariateParishQuery, VicariateSummary } from '../types/Vicariate.types'

const route = (action: string) => apiPath('diocese', 'Vicariate', action)
const importRoute = (action: string) => apiPath('diocese', 'VicariateImport', action)

/**
 * The vicariates of the signed-in user's diocese (Diocese API, `VicariateController`): the list is paged, sorted and searched on the server
 * (rule F-14), ids travel in the query string. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const vicariateService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<VicariateSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<VicariateSummary>>>(route('GetVicariates'), { params: query })),

  get: async (id: number): Promise<ApiResult<Vicariate>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Vicariate>>(route('GetVicariate'), { params: { id } })),

  options: async (): Promise<ApiResult<VicariateOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<VicariateOptions>>(route('GetVicariateOptions'))),

  /** Adds a vicariate; the answer's data is the new id. */
  create: async (input: VicariateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveVicariate'), input)),

  update: async (id: number, input: VicariateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateVicariate'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteVicariate'), { params: { id } })),

  /** The parishes of one vicariate (the grid of the vicariate form), paged on the server through `Parish/GetParishes?vicariateId=`. */
  parishes: async (query: VicariateParishQuery): Promise<ApiResult<PagedResult<VicariateParish>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<VicariateParish>>>(apiPath('diocese', 'Parish', 'GetParishes'), { params: query })),

  /** The parishes of the diocese that are not in the vicariate (the "Add Parish To The Vicariate" dialog): a bounded list of one diocese. */
  parishOptions: async (id: number): Promise<ApiResult<VicariateParishOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<VicariateParishOption[]>>(route('GetVicariateParishOptions'), { params: { id } })),

  /** Moves the chosen parishes into the vicariate. */
  addParishes: async (input: VicariateParishInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('AddParishesToVicariate'), input)),

  /** The Excel template of the import (the Vicariate worksheet, the list of vicars and the instructions) as a file; it needs the bearer token, so the browser cannot fetch it from a link. */
  importTemplate: async (): Promise<Blob> =>
    await httpClient.get<Blob>(importRoute('GetVicariateTemplate'), { responseType: 'blob' }),

  /** Checks a filled workbook on the server without saving anything; a workbook that can be read answers 200 even when rows have errors. */
  importValidate: async (file: File): Promise<ApiResult<VicariateImportResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<VicariateImportResult>>(importRoute('ValidateVicariateImport'), toFormData({ file }))),

  /** Checks the workbook again and saves every row or none (201, or 422 with the same shape as the validation when the file has errors). */
  importCommit: async (file: File): Promise<ApiResult<VicariateImportCommitResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<VicariateImportCommitResult>>(importRoute('CommitVicariateImport'), toFormData({ file }))),
}
