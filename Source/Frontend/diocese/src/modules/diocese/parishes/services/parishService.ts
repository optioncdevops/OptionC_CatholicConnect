import { notFoundAsNull } from '@app/api/notFoundAsNull'
import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ParishDetail, ParishImportCommitResult, ParishImportResult, ParishInput, ParishOptions, ParishQuery, ParishSummary } from '../types/Parish.types'

const route = (action: string) => apiPath('diocese', 'Parish', action)
const importRoute = (action: string) => apiPath('diocese', 'ParishImport', action)

/**
 * The parishes of the signed-in user's diocese (Diocese API, `ParishController`): the list is paged, sorted and searched on the server
 * (rule F-14) and can be limited to one vicariate; ids travel in the query string; the logo is an image the API serves with the bearer token and
 * accepts as a multipart upload. Every method returns an `ApiResult` with the API's message (rule F-11), except `logo`, which is the image itself. The administrator account is sent by an add only (an update keeps it); its password is never returned.
 */
export const parishService = {
  list: async (query: ParishQuery): Promise<ApiResult<PagedResult<ParishSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishSummary>>>(route('GetParishes'), { params: query })),

  /** One parish with its mission parishes, administrator login and clergy. */
  get: async (id: number): Promise<ApiResult<ParishDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishDetail>>(route('GetParish'), { params: { id } })),

  options: async (): Promise<ApiResult<ParishOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishOptions>>(route('GetParishOptions'))),

  /** Adds a parish with its administrator login and clergy; the answer's data is the new id. */
  create: async (input: ParishInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveParish'), input)),

  update: async (id: number, input: ParishInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateParish'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteParish'), { params: { id } })),

  /** The logo as an image (printed on the parish's certificates), or `null` when the parish has none (the API answers 404). */
  logo: async (id: number): Promise<Blob | null> =>
    await notFoundAsNull(httpClient.get<Blob>(route('GetParishLogo'), { params: { id }, responseType: 'blob' })),

  /** Uploads the logo (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadLogo: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveParishLogo'), toFormData({ id, image }))),

  removeLogo: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteParishLogo'), { params: { id } })),

  /** The Excel template of the import (the Parish worksheet, the lists of vicariates, pastors, countries and states and the instructions) as a file; it needs the bearer token, so the browser cannot fetch it from a link. */
  importTemplate: async (): Promise<Blob> =>
    await httpClient.get<Blob>(importRoute('GetParishTemplate'), { responseType: 'blob' }),

  /** Checks the workbook on the server without saving anything; the answer lists every row and every error (a file with errors is still a 200). */
  importValidate: async (file: File): Promise<ApiResult<ParishImportResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ParishImportResult>>(importRoute('ValidateParishImport'), toFormData({ file }))),

  /** Saves every row of the workbook as a parish with its administrator login, or none; a file with errors is refused with a 422 that carries the same validation. */
  importCommit: async (file: File): Promise<ApiResult<ParishImportCommitResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ParishImportCommitResult>>(importRoute('CommitParishImport'), toFormData({ file }))),}
