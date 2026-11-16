import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChangePasswordInput, ForgotPasswordInput, ResetPasswordInput } from '../types/Password.types'

const route = (action: string) => apiPath('donor', 'Authentication', action)

/**
 * The password calls of the Donor API (`AuthenticationController`). Forgot and reset are anonymous (the user cannot sign in), so a 401 there must
 * never sign anybody out (`skipAuthRedirect`). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const passwordService = {
  /** Asks for a reset link; the API answers with the same neutral message whether or not the account exists. */
  forgot: async (input: ForgotPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ForgotPassword'), input, { skipAuthRedirect: true })),

  /** Sets the new password with the one-time token of the mail link; an invalid or expired token is refused with the API's text. */
  reset: async (input: ResetPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ResetPassword'), input, { skipAuthRedirect: true })),

  /** Changes the password of the signed-in user; the API checks the current password. */
  change: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ChangePassword'), input)),
}
