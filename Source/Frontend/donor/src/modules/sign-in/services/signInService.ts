import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DonorLaunchAnswer, DonorSignInAnswer, LaunchCredential, LaunchOutcome, SelectOrganizationInput, SignInInput, SignInOutcome } from '../types/SignIn.types'
import { toSignInOutcome } from '../utils/signInUtils'

const route = (action: string) => apiPath('donor', 'Authentication', action)

/**
 * The sign-in of the Donor app (Donor API, `AuthenticationController`). A refused call never signs anybody out (`skipAuthRedirect`), so the page
 * can show the API's message. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const signInService = {
  /** Signs in; an Admin with several organisations gets `requiresOrganization` and the list to choose from. */
  signIn: async (input: SignInInput): Promise<ApiResult<SignInOutcome>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<DonorSignInAnswer>>(route('SignIn'), input, { skipAuthRedirect: true }))
    return { ...result, data: toSignInOutcome(result.data) }
  },

  /**
   * Signs in from the CFR app hub with the one-time code CFR put in the launch URL (the API exchanges it with CFR, which proves the e-mail) or the hand-over token of the other app. Like `signIn`, an Admin
   * with several organisations gets `requiresOrganization`; the widget values come back to be kept once the session is complete.
   */
  launch: async (credential: LaunchCredential): Promise<ApiResult<LaunchOutcome>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<DonorLaunchAnswer>>(route('AuthenticateLaunch'), credential, { skipAuthRedirect: true }))
    const { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId } = result.data
    return { ...result, data: { outcome: toSignInOutcome(result.data), cfr: { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId }, redirectUrl: result.data.redirectUrl } }
  },

  /** Scopes the session to the chosen organisation with the token of the sign-in (not kept in the session until the choice is made); a new token comes back. */
  selectOrganization: async ({ token, organizationId }: SelectOrganizationInput): Promise<ApiResult<SignInOutcome>> => {
    const result = unwrapEnvelope(
      await httpClient.post<ApiResponse<DonorSignInAnswer>>(route('SelectOrganization'), { organizationId }, { skipAuthRedirect: true, headers: { Authorization: `Bearer ${token}` } }),
    )
    return { ...result, data: toSignInOutcome(result.data) }
  },
}
