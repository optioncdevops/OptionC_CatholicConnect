import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DioceseProfile, VicariateProfile } from '../types/ChurchProfile.types'

const route = (action: string) => apiPath('parish', 'ChurchProfile', action)

/**
 * The Diocese and Vicariate pages (Parish API, `ChurchProfileController`, read only): the diocese and the vicariate of the signed-in user's parish.
 * The parish is never sent: the API takes it from the token. Each method returns an `ApiResult` with the API's message (rule F-11).
 */
export const churchProfileService = {
  diocese: async (): Promise<ApiResult<DioceseProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseProfile>>(route('GetDiocese'))),

  /** A parish without a vicariate gets a 404 whose message the page shows ("The Parish Has No Vicariate."). */
  vicariate: async (): Promise<ApiResult<VicariateProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<VicariateProfile>>(route('GetVicariate'))),
}
