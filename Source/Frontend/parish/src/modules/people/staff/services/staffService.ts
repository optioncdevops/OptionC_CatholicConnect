import { notFoundAsNull } from '@app/api/notFoundAsNull'
import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { StaffDetail, StaffInput, StaffOptions, StaffQuery, StaffRow, StaffUpdateInput } from '../types/Staff.types'

const route = (action: string) => apiPath('parish', 'Staff', action)

/**
 * Staff (Parish API, `StaffController`, feature 7): the staff accounts of the signed-in user's parish with their roles, contact details and photo.
 * The list is paged, searched and sorted on the server; ids travel in the query string; a save is a multipart form (the photo as a file part, the
 * roles as repeated `roleIds` parts); the signature has its own calls (multipart `id`, `image`). The parish is never sent and the roles the user may
 * give are decided by the API. Every method returns an `ApiResult` with the API's message (rule F-11), except `photo` and `signature`, which are the
 * image file itself.
 */
export const staffService = {
  list: async (query: StaffQuery): Promise<ApiResult<PagedResult<StaffRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffRow>>>(route('GetStaffList'), { params: query })),

  get: async (id: number): Promise<ApiResult<StaffDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffDetail>>(route('GetStaff'), { params: { id } })),

  options: async (): Promise<ApiResult<StaffOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffOptions>>(route('GetStaffOptions'))),

  /** The photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a staff member without a photo is a 404. */
  photo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetStaffPhoto'), { params: { id }, responseType: 'blob' }),

  /** Saves the staff member as a multipart form; the answer's data is the new id (201). */
  create: async (input: StaffInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveStaff'), toFormData({ ...input }))),

  /** Saves the staff member as a multipart form (a new photo as a file part, or the removal switch). */
  update: async (input: StaffUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateStaff'), toFormData({ ...input }))),

  archive: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ArchiveStaff'), null, { params: { id } })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteStaff'), { params: { id } })),

  /** The signature as an image (printed on certificates), or `null` when the staff member has none (the API answers 404). */
  signature: async (id: number): Promise<Blob | null> =>
    await notFoundAsNull(httpClient.get<Blob>(route('GetStaffSignature'), { params: { id }, responseType: 'blob' })),

  /** Uploads the signature (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadSignature: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveStaffSignature'), toFormData({ id, image }))),

  removeSignature: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteStaffSignature'), { params: { id } })),
}
