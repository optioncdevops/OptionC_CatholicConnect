import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyProfile } from '../types/FamilyProfile.types'

const route = (action: string) => apiPath('parish', 'FamilyProfile', action)

/**
 * Family Profile (Parish API, `FamilyProfileController`, feature 301, phase 16 step B): the signed-in member's own family, read only. No identifier is sent;
 * the server finds the member from the token. Returns an `ApiResult` with the API's message (rule F-11).
 */
export const familyProfileService = {
  get: async (): Promise<ApiResult<FamilyProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyProfile>>(route('GetMyFamilyProfile'))),
}
