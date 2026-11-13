import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toLoginResult, type LoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'
import type { ConsumeLoginTransferInput } from '../types/AutoLogin.types'

/**
 * The "sign in as" of the Acutis portal (Diocese API, `AuthenticationController`). The call is anonymous (nobody is signed in yet) and answers the same
 * result as `SignIn`, so a refused or expired transfer (a 4xx) must not sign anybody out: `skipAuthRedirect`. The transfer is single-use and short-lived.
 */
export const autoLoginService = {
  /** Exchanges the transfer id for a session: the token, the user, the roles and the menu, exactly as a sign-in. */
  consume: async (input: ConsumeLoginTransferInput): Promise<ApiResult<LoginResult>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(apiPath('diocese', 'Authentication', 'ConsumeLoginTransfer'), input, { skipAuthRedirect: true }))
    return { ...result, data: toLoginResult(result.data) }
  },
}
