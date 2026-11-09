import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import type { DioceseInput, DioceseOptions, DioceseProfile } from '@app/types/diocese'
import { mockDiocese } from '@mocks/diocese'

const route = (action: string) => apiPath('diocese', 'Diocese', action)

/**
 * The signed-in user's diocese (Diocese API, `DioceseController`). The diocese is always the one in the user's token, so no call sends a
 * diocese id. Every method returns an `ApiResult` with the API's message (rule F-11); `VITE_DATA_SOURCE=mock` answers from `src/mocks`.
 */
export const dioceseService = {
  get: async (): Promise<ApiResult<DioceseProfile>> =>
    unwrapEnvelope(env.useMockApi ? await mockDiocese.get() : await httpClient.get<ApiResponse<DioceseProfile>>(route('GetDiocese'))),

  options: async (): Promise<ApiResult<DioceseOptions>> =>
    unwrapEnvelope(env.useMockApi ? await mockDiocese.options() : await httpClient.get<ApiResponse<DioceseOptions>>(route('GetDioceseOptions'))),

  update: async (input: DioceseInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(env.useMockApi ? await mockDiocese.update(input) : await httpClient.put<ApiResponse<null>>(route('UpdateDiocese'), input)),
}
