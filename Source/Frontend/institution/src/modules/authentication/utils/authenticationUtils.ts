import { joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CfrLaunchInput,
  ChooseInstitutionState,
  ForgotPasswordFormValues,
  InstitutionOption,
  SetPasswordFormValues,
  SetPasswordInput,
  SignInFormValues,
} from '../types/Authentication.types'

/** The public routes of the module (the mail link is `/set-password?token=...`, the CFR launch `/sso/authorization?code=...`) and the dashboard they lead to. */
export const AUTHENTICATION_PATHS = Object.freeze({
  login: '/login',
  chooseInstitution: '/choose-institution',
  forgot: '/forgot-password',
  setPassword: '/set-password',
  launch: '/sso/authorization',
  dashboard: '/',
} as const)

/** The name of the query parameter that carries the one-time token of the mail link. */
export const SET_PASSWORD_TOKEN_PARAM = 'token'

/** The query parameters CFR puts in the launch address: the one-time code, the entity kind and the institution the person clicked in the app hub. */
export const CFR_LAUNCH_PARAMS = Object.freeze({
  code: 'code',
  entityType: 'entityType',
  entityId: 'entityId',
} as const)

/** The one-time token of the mail link (`location.search`), or `''` when there is none. It is read once and kept in memory only: never logged, never stored. */
export const setPasswordTokenFromSearch = (search: string): string => new URLSearchParams(search).get(SET_PASSWORD_TOKEN_PARAM)?.trim() ?? ''

/**
 * The launch input read from the address (`location.search`), or `null` when there is no code. The entity kind and id are left out when they are blank (or the
 * id is not a positive number): the API then opens the one institution of the account, or asks for the choice.
 */
export const launchInputFromSearch = (search: string): CfrLaunchInput | null => {
  const params = new URLSearchParams(search)
  const code = params.get(CFR_LAUNCH_PARAMS.code)?.trim() ?? ''
  if (code === '') return null
  const entityType = params.get(CFR_LAUNCH_PARAMS.entityType)?.trim() ?? ''
  const entityId = toPositiveInt(params.get(CFR_LAUNCH_PARAMS.entityId))
  return { code, ...(entityType === '' ? {} : { entityType }), ...(entityId === undefined ? {} : { entityId }) }
}

/** The page the sign-in returns to (the protected page the visitor asked for), or the dashboard. */
export const returnPathFromState = (state: unknown): string => {
  if (typeof state !== 'object' || state === null || !('from' in state)) return AUTHENTICATION_PATHS.dashboard
  return typeof state.from === 'string' && state.from.startsWith('/') ? state.from : AUTHENTICATION_PATHS.dashboard
}

/** The state of Choose Your Institution (`location.state`), or `null` when the page was opened without a sign-in (a bookmark, a new tab). */
export const chooseStateFromLocation = (state: unknown): ChooseInstitutionState | null => {
  if (typeof state !== 'object' || state === null || !('choice' in state)) return null
  const { choice } = state as Partial<ChooseInstitutionState>
  return choice && typeof choice.token === 'string' && Array.isArray(choice.institutions) ? (state as ChooseInstitutionState) : null
}

/** The line under an institution's name on Choose Your Institution: its type and city. */
export const institutionSummary = (option: InstitutionOption): string => joinFilled([option.institutionTypeName, option.city])

/** A new sign-in form. */
export const emptySignIn = (): SignInFormValues => ({ email: '', password: '' })

/** A new forgot password form. */
export const emptyForgotPassword = (): ForgotPasswordFormValues => ({ email: '' })

/** A new set password form. */
export const emptySetPassword = (): SetPasswordFormValues => ({ newPassword: '', confirmPassword: '' })

/** The body of a set password: the token of the link and the two passwords exactly as typed (a password is never trimmed). */
export const toSetPasswordInput = (token: string, values: SetPasswordFormValues): SetPasswordInput => ({ token, newPassword: values.newPassword, confirmPassword: values.confirmPassword })
