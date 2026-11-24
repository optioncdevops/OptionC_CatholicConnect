import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toLoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'
import type { CfrLaunchAnswer, CfrLaunchInput, CfrLaunchOutcome } from '../types/CfrLaunch.types'

/**
 * The CFR launch of the Diocese app (Diocese API, `AuthenticationController`). The call is anonymous (nobody is signed in yet) and a refused code (a 4xx) must
 * not sign anybody out: `skipAuthRedirect`. The e-mail of the person comes only from CFR, never from the browser.
 */
export const cfrLaunchService = {
  /** Exchanges the one-time code for a session (token, user, roles, menu) and the widget values, or for the address of the other app. */
  launch: async (input: CfrLaunchInput): Promise<ApiResult<CfrLaunchOutcome>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<CfrLaunchAnswer>>(apiPath('diocese', 'Authentication', 'AuthenticateLaunch'), input, { skipAuthRedirect: true }))
    const { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId, redirectUrl } = result.data
    const cfr = { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId }
    const session = redirectUrl ? null : toLoginResult(result.data as SignInAnswer)
    return { ...result, data: { session, cfr, redirectUrl: redirectUrl ?? null } }
  },
}
