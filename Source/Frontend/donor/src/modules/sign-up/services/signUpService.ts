import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CheckEmailAnswer, CheckEmailInput, RegistrationOrganization, SignUpInput } from '../types/SignUp.types'

const route = (action: string) => apiPath('donor', 'Registration', action)

/**
 * The public sign-up of the Donor API (`RegistrationController`, all anonymous): a 401 never signs anybody out (`skipAuthRedirect`). Every method
 * returns an `ApiResult` with the API's message (rule F-11). The role is always Donor; the API decides it, never the browser.
 */
export const signUpService = {
  /** The organisations open for sign-up (a bounded reference list). */
  organizations: async (): Promise<ApiResult<RegistrationOrganization[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RegistrationOrganization[]>>(route('GetOrganizations'), { skipAuthRedirect: true })),

  /** Whether the e-mail is new, an existing account, or already a member of the organisation. */
  checkEmail: async (input: CheckEmailInput): Promise<ApiResult<CheckEmailAnswer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CheckEmailAnswer>>(route('CheckEmail'), input, { skipAuthRedirect: true })),

  /** Creates the account (or adds the existing one to the organisation) as a Donor. */
  signUp: async (input: SignUpInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('SignUp'), input, { skipAuthRedirect: true })),
}
