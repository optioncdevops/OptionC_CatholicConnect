import { notFoundAsNull } from '@app/api/notFoundAsNull'
import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { StaffDetail, StaffImportCommitResult, StaffImportResult, StaffInput, StaffOptions, StaffQuery, StaffSummary } from '../types/Staff.types'

const route = (action: string) => apiPath('diocese', 'Staff', action)
const importRoute = (action: string) => apiPath('diocese', 'StaffImport', action)

/**
 * The staff of the signed-in user's diocese (Diocese API, `StaffController`): the list is paged, sorted and searched on the server (rule F-14); ids travel in the query string; the photo
 * and the signature are images the API serves with the bearer token and accepts as a multipart upload. Every method returns an `ApiResult` with the API's message (rule F-11). The password is sent only
 * when typed and is never returned.
 */
export const staffService = {
  list: async (query: StaffQuery): Promise<ApiResult<PagedResult<StaffSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffSummary>>>(route('GetStaffMembers'), { params: query })),

  /** One staff member with the ids of every role. */
  get: async (id: number): Promise<ApiResult<StaffDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffDetail>>(route('GetStaff'), { params: { id } })),

  options: async (): Promise<ApiResult<StaffOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffOptions>>(route('GetStaffOptions'))),

  /** Adds a staff member with the account, roles and profile; the answer's data is the new id. */
  create: async (input: StaffInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveStaff'), input)),

  update: async (id: number, input: StaffInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateStaff'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteStaff'), { params: { id } })),

  /** The photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a staff member without one is a 404. */
  photo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetStaffPhoto'), { params: { id }, responseType: 'blob' }),

  /** Uploads the photo (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadPhoto: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveStaffPhoto'), toFormData({ id, image }))),

  removePhoto: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteStaffPhoto'), { params: { id } })),

  /** The signature as an image (printed on certificates), or `null` when the staff member has none (the API answers 404). */
  signature: async (id: number): Promise<Blob | null> =>
    await notFoundAsNull(httpClient.get<Blob>(route('GetStaffSignature'), { params: { id }, responseType: 'blob' })),

  /** Uploads the signature (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadSignature: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveStaffSignature'), toFormData({ id, image }))),

  removeSignature: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteStaffSignature'), { params: { id } })),

  /** The Excel template of the import (the Staff worksheet, the lists of roles, blood groups, parishes, mission parishes, countries and states and the instructions) as a file; it needs the bearer token, so the browser cannot fetch it from a link. */
  importTemplate: async (): Promise<Blob> =>
    await httpClient.get<Blob>(importRoute('GetStaffTemplate'), { responseType: 'blob' }),

  /** Checks the workbook on the server without saving anything; the answer lists every row and every problem. */
  importValidate: async (file: File): Promise<ApiResult<StaffImportResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StaffImportResult>>(importRoute('ValidateStaffImport'), toFormData({ file }))),

  /** Saves every row of the workbook as a staff member with a sign-in account (all or none), all with the one default password typed twice; the password is never returned. */
  importCommit: async (file: File, defaultPassword: string, confirmPassword: string): Promise<ApiResult<StaffImportCommitResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StaffImportCommitResult>>(importRoute('CommitStaffImport'), toFormData({ file, defaultPassword, confirmPassword }))),
}
