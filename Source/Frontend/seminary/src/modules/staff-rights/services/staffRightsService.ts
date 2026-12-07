import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { UserRightInput, UserRightResultRow } from '../types/StaffRights.types'

const route = (action: string) => apiPath('seminary', 'Staff', action)

/**
 * Staff Rights (Seminary API, `StaffController`): the user rights of the staff of the seminary the token names. Every method returns an `ApiResult` with the
 * API's message (rule F-11).
 */
export const staffRightsService = {
  rights: async (): Promise<ApiResult<UserRightResultRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<UserRightResultRow[]>>(route('GetUserRights'))),

  saveRights: async (rows: UserRightInput[]): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveUserRights'), { rows })),
}
