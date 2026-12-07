import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { StaffActiveInput, StaffAddInput, StaffDetail, StaffOptions, StaffQuery, StaffRow, StaffUpdateInput } from '../types/Staff.types'

const route = (action: string) => apiPath('seminary', 'Staff', action)

/**
 * The Staff tab of User Details (Seminary API, `StaffController`, feature 12 Staff Rights): the staff of the seminary the token names, paged on the server
 * (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const staffService = {
  list: async (query: StaffQuery): Promise<ApiResult<PagedResult<StaffRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffRow>>>(route('GetStaffList'), { params: query })),

  get: async (id: number): Promise<ApiResult<StaffDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffDetail>>(route('GetStaff'), { params: { id } })),

  /** The lists of the form: the roles the stored procedure defines (number and name), the prefixes, the countries and the states. */
  options: async (): Promise<ApiResult<StaffOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffOptions>>(route('GetStaffOptions'))),

  /** The photo as an image (it needs the bearer token, so an img src cannot fetch it); a staff member without one is a 404. */
  photo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetStaffPhoto'), { params: { id }, responseType: 'blob' }),

  /** Uploads the photo (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadPhoto: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveStaffPhoto'), toFormData({ id, file: image }))),

  removePhoto: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteStaffPhoto'), { params: { id } })),

  /** Adds a staff member; the answer's data is the new id. */
  add: async (input: StaffAddInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveStaff'), input)),

  update: async (input: StaffUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateStaff'), input)),

  /** Makes the sign-in account active or inactive (the Administrator and the caller cannot be made inactive). */
  setActive: async (input: StaffActiveInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetStaffActive'), input)),

  /** Ends the access today. */
  endAccess: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('EndStaffAccess'), { id })),
}
