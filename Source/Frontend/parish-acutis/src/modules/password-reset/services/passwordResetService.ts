import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ForgotPasswordInput, ResetPasswordInput } from '../types/PasswordReset.types'

const route = (action: string) => apiPath('parishAcutis', 'Authentication', action)

/**
 * The password reset of the Acutis portal (ParishAcutis API, `AuthenticationController`). Both calls are anonymous (the user cannot sign in), so a
 * 401 must never sign anybody out: `skipAuthRedirect`. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const passwordResetService = {
  /** Asks for a reset link; the API answers 200 with the same neutral message whether or not the account exists. */
  forgot: async (input: ForgotPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ForgotPassword'), input, { skipAuthRedirect: true })),

  /** Checks the one-time token of the mail link before the form is shown; an invalid or expired token is a 422 with the API's text. */
  validateToken: async (token: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ValidateResetToken'), { token }, { skipAuthRedirect: true })),

  /** Sets the new password with the one-time token of the mail link; an invalid or expired token is a 422 with the API's text. */
  reset: async (input: ResetPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ResetPassword'), input, { skipAuthRedirect: true })),
}
