import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ForgotPasswordInput, ResetPasswordInput } from '../types/Authentication.types'

const route = (action: string) => apiPath('diocese', 'CongregationAuthentication', action)

/**
 * The password reset of the Congregation portal (Diocese API, `CongregationAuthentication`, README 10.2). Both calls are anonymous (the user cannot sign in),
 * so a 401 must never sign anybody out: `skipAuthRedirect`. The sign-in itself is `authService.login` (shared). Every method returns an `ApiResult` (rule F-11).
 */
export const authenticationService = {
  /** Asks for a reset link; the API answers with the same neutral message whether or not the account exists. */
  forgot: async (input: ForgotPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ForgotPassword'), input, { skipAuthRedirect: true })),

  /** Sets the new password with the one-time token of the mail link; an invalid or expired token is refused with the text of the API. */
  reset: async (input: ResetPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ResetPassword'), input, { skipAuthRedirect: true })),
}
