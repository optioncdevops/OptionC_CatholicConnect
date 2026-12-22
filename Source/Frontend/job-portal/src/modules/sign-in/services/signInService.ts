import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AccountResult, AccountSession, AccountTokenAnswer, ChooseAccountInput, LaunchOutcome, LaunchSignInAnswer, LaunchSignInInput } from '../types/SignIn.types'
import { toAccountSession, toLaunchOutcome } from '../utils/signInUtils'

const route = (action: string) => apiPath('jobPortal', 'Authentication', action)

/**
 * The sign-in of the Job Portal app (Job Portal API, `AuthenticationController`). The launch is anonymous and a refused code must not sign anybody out
 * (`skipAuthRedirect`); the other calls carry the bearer token, and a 401 (the account is no longer active) signs the person out through `httpClient`.
 * Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const signInService = {
  /** Exchanges the one-time code of a CFR launch for the session of the first account, the list of accounts and the widget values. */
  launch: async (input: LaunchSignInInput): Promise<ApiResult<LaunchOutcome>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<LaunchSignInAnswer>>(route('AuthenticateLaunch'), input, { skipAuthRedirect: true }))
    return { ...result, data: toLaunchOutcome(result.data) }
  },

  /** The account the stored token belongs to, read again from the database. */
  getSession: async (): Promise<ApiResult<AccountResult>> => unwrapEnvelope(await httpClient.get<ApiResponse<AccountResult>>(route('GetSession'))),

  /** Every active account of the signed-in person. */
  getAccounts: async (): Promise<ApiResult<AccountResult[]>> => unwrapEnvelope(await httpClient.get<ApiResponse<AccountResult[]>>(route('GetAccounts'))),

  /** Switches the session to another account of the same person: a new token comes back. */
  chooseAccount: async (input: ChooseAccountInput): Promise<ApiResult<AccountSession>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<AccountTokenAnswer>>(route('ChooseAccount'), input))
    return { ...result, data: toAccountSession(result.data) }
  },
}
