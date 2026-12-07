import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SeminaryProfile, SeminaryProfileInput } from '../types/SeminaryProfile.types'

const route = (action: string) => apiPath('seminary', 'SeminaryProfile', action)

/** The seminary the person is working in (Seminary API, `SeminaryProfileController`; the token names the seminary). Every method returns an `ApiResult` with the API's message (rule F-11). */
export const seminaryProfileService = {
  get: async (): Promise<ApiResult<SeminaryProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminaryProfile>>(route('GetProfile'))),

  update: async (input: SeminaryProfileInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateProfile'), input)),
}
