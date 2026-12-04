import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { participantHttp } from '@modules/participant-session'
import type { CaptchaChallenge, ChangePasswordInput, CountryQuery, CountryRow, ParticipantProfile, SignInAnswer, SignInInput, SignUpInput, StateQuery, StateRow, VerifyEmailInput } from '../types/Account.types'

const route = (action: string) => apiPath('event', 'ParticipantAccount', action)
const publicRoute = (action: string) => apiPath('event', 'PublicEvent', action)

/**
 * Participant accounts (Event API, `ParticipantAccountController`, the Participant token; `PublicEventController` for the countries and states).
 * A refused sign-in or sign-up does not sign anyone out (`skipAuthRedirect`), so the form shows the API's message. Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const accountService = {
  captcha: async (): Promise<ApiResult<CaptchaChallenge>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<CaptchaChallenge>>(route('GetCaptcha'), { skipAuthRedirect: true })),
  signIn: async (input: SignInInput): Promise<ApiResult<SignInAnswer>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<SignInAnswer>>(route('SignIn'), input, { skipAuthRedirect: true })),

  /** Creates the account (201). The answer is the same for a new and a used e-mail and carries no token: the participant signs in next (security review M3). */
  signUp: async (input: SignUpInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<null>>(route('SignUp'), input, { skipAuthRedirect: true })),

  profile: async (): Promise<ApiResult<ParticipantProfile>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<ParticipantProfile>>(route('GetProfile'))),

  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<null>>(route('ChangePassword'), input)),

  /** Mails a new six-digit code; the code never comes back to the browser. */
  sendCode: async (): Promise<ApiResult<null>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<null>>(route('SendVerificationCode'))),

  verifyEmail: async (input: VerifyEmailInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<null>>(route('VerifyEmail'), input)),

  countries: async (query: CountryQuery): Promise<ApiResult<PagedResult<CountryRow>>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<PagedResult<CountryRow>>>(publicRoute('GetCountries'), { params: query })),

  states: async (query: StateQuery): Promise<ApiResult<PagedResult<StateRow>>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<PagedResult<StateRow>>>(publicRoute('GetStates'), { params: query })),
}
