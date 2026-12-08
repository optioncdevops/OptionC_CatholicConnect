import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toLoginResult, type LoginResult } from '@app/services/authService'
import type {
  CfrLaunchInput,
  ForgotPasswordInput,
  InstitutionLaunchAnswer,
  InstitutionSignInAnswer,
  LaunchOutcome,
  SelectInstitutionInput,
  SetPasswordInput,
  SignInInput,
  SignInOutcome,
} from '../types/Authentication.types'

const route = (action: string) => apiPath('institution', 'Authentication', action)

/** The session of an answer, or the choice when the account opens more than one institution (IN19). */
const toOutcome = (answer: InstitutionSignInAnswer): SignInOutcome =>
  answer.requiresInstitutionChoice
    ? { session: null, choice: { token: answer.token, institutions: answer.institutions } }
    : { session: toLoginResult(answer), choice: null }

/**
 * The sign-in of the Institution portal (Institution API, `Authentication`, Institutions IN2). The anonymous calls (sign in, CFR launch, forgot and set
 * password) and the institution choice must never sign anybody out on a 401 (`skipAuthRedirect`): the page shows the API's message instead. The choice
 * token is sent only to `SelectInstitution`, and only while no session is stored (the shared client then adds no token of its own). Every method returns
 * an `ApiResult` (rule F-11).
 */
export const authenticationService = {
  /** Signs in with e-mail and password: the session of the one institution, or the choice token and the institutions to choose from. */
  signIn: async (input: SignInInput): Promise<ApiResult<SignInOutcome>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<InstitutionSignInAnswer>>(route('SignIn'), input, { skipAuthRedirect: true }))
    return { ...result, data: toOutcome(result.data) }
  },

  /** Exchanges the one-time code of a CFR launch for a session (or the choice) and the widget values. The e-mail comes only from CFR, never from the browser. */
  launch: async (input: CfrLaunchInput): Promise<ApiResult<LaunchOutcome>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<InstitutionLaunchAnswer>>(route('AuthenticateLaunch'), input, { skipAuthRedirect: true }))
    const { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId } = result.data
    return { ...result, data: { ...toOutcome(result.data), cfr: { cfrUserId, cfrEmail, cfrLaunchToken, cfrProductId } } }
  },

  /** Opens the chosen institution with the choice token; the answer carries the session (token, user, role, menu) of that institution. */
  selectInstitution: async (choiceToken: string, input: SelectInstitutionInput): Promise<ApiResult<LoginResult>> => {
    const result = unwrapEnvelope(
      await httpClient.post<ApiResponse<InstitutionSignInAnswer>>(route('SelectInstitution'), input, { skipAuthRedirect: true, headers: { Authorization: `Bearer ${choiceToken}` } }),
    )
    return { ...result, data: toLoginResult(result.data) }
  },

  /** Asks for a link to set a new password; the API answers with the same neutral message whether or not the account exists. */
  forgotPassword: async (input: ForgotPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ForgotPassword'), input, { skipAuthRedirect: true })),

  /** Sets the password with the one-time token of the mail link (invitation or forgot password); an invalid or expired token is refused with the API's text. */
  setPassword: async (input: SetPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('SetPassword'), input, { skipAuthRedirect: true })),
}
