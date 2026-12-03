import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { StaffAddInput, StaffDetail, StaffQuery, StaffRow, StaffUpdateInput } from '../types/Staff.types'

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

  /** Adds a staff member; the answer's data is the new id. */
  add: async (input: StaffAddInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveStaff'), input)),

  update: async (input: StaffUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateStaff'), input)),

  /** Ends the access today. */
  endAccess: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('EndStaffAccess'), { id })),
}
