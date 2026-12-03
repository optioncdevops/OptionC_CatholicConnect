import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SeminaryChoice, SignInAnswer } from '../types/SignIn.types'

const route = (action: string) => apiPath('seminary', 'Authentication', action)

/** Sign-in of the Seminary Portal (Seminary API, `AuthenticationController`). Every method returns an `ApiResult` with the API's message (rule F-11). */
export const signInService = {
  signIn: async (email: string, password: string): Promise<ApiResult<SignInAnswer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(route('SignIn'), { email, password }, { skipAuthRedirect: true })),

  /** The seminaries the signed-in person is linked to. */
  mySeminaries: async (): Promise<ApiResult<SeminaryChoice[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminaryChoice[]>>(route('GetMySeminaries'))),

  /** Opens a seminary: a new token, menu and rights for it. */
  chooseSeminary: async (seminaryId: number): Promise<ApiResult<SignInAnswer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(route('ChooseSeminary'), { seminaryId })),
}
