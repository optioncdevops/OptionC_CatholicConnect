import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { appConfig } from '@app/config/app.config'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toLoginResult } from '@app/services/authService'
import type { LaunchAnswer, LaunchCredential, LaunchResult } from '../types/Launch.types'

/** Sign-in from the CFR app hub. */
export const launchService = {
  /**
   * Sends the one-time code CFR put in the launch URL (the API exchanges it with CFR, which proves the e-mail) or the hand-over token of the other app, and
   * signs in the matching account.
   * A refused launch does not sign anyone out (`skipAuthRedirect`), so the page can show the API's message.
   */
  signIn: async (credential: LaunchCredential): Promise<ApiResult<LaunchResult>> => {
    // The one text written here is the developer note for an app whose API does not issue tokens; it is not an API message.
    if (!appConfig.authApi) throw new Error('Sign-in is not available yet: the backend of this app does not issue tokens.')
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<LaunchAnswer>>(apiPath(appConfig.authApi, 'Authentication', 'AuthenticateLaunch'), credential, { skipAuthRedirect: true }))
    const { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId } = result.data
    return { ...result, data: { login: toLoginResult(result.data), cfr: { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId }, redirectUrl: result.data.redirectUrl } }
  },
}
