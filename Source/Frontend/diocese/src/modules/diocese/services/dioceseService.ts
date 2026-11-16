import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DioceseInput, DioceseOptions, DioceseProfile } from '../types/Diocese.types'

const route = (action: string) => apiPath('diocese', 'Diocese', action)

/**
 * The signed-in user's diocese (Diocese API, `DioceseController`). The diocese is always the one in the user's token, so no call sends a
 * diocese id. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const dioceseService = {
  get: async (): Promise<ApiResult<DioceseProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseProfile>>(route('GetDiocese'))),

  options: async (): Promise<ApiResult<DioceseOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseOptions>>(route('GetDioceseOptions'))),

  update: async (input: DioceseInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDiocese'), input)),
}
