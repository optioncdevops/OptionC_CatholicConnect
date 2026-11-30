import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ArchivedStaffQuery, ArchivedStaffRow } from '../types/ArchivedMember.types'

const route = (action: string) => apiPath('parish', 'Staff', action)

/**
 * The staff part of Archive Users (Parish API, `StaffController`, feature 86 on the actions): the archived staff of the signed-in user's parish.
 * The list is paged, searched and sorted on the server; a restore puts the staff member back on the Staff screen with the account active again.
 * The parish is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const archivedStaffService = {
  list: async (query: ArchivedStaffQuery): Promise<ApiResult<PagedResult<ArchivedStaffRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ArchivedStaffRow>>>(route('GetArchivedStaff'), { params: query })),

  restore: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RestoreStaff'), null, { params: { id } })),
}
