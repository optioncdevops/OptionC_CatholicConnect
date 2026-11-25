import type { ForgotPasswordFormValues, ResetPasswordFormValues, ResetPasswordInput, SignInFormValues } from '../types/Authentication.types'

/** The public routes of the module (the reset link of the mail is `/reset-password?token=...`). */
export const AUTHENTICATION_PATHS = Object.freeze({
  login: '/login',
  forgot: '/forgot-password',
  reset: '/reset-password',
} as const)

/** The name of the query parameter that carries the one-time token of the mail link. */
export const RESET_TOKEN_PARAM = 'token'

/** The one-time token of the reset link (`location.search`), or `''` when there is none. It is read once and kept in memory only: never logged, never stored. */
export const resetTokenFromSearch = (search: string): string => new URLSearchParams(search).get(RESET_TOKEN_PARAM)?.trim() ?? ''

/** The page the sign-in returns to (the protected page the visitor asked for), or the dashboard. */
export const returnPathFromState = (state: unknown): string => {
  if (typeof state !== 'object' || state === null || !('from' in state)) return '/'
  return typeof state.from === 'string' && state.from.startsWith('/') ? state.from : '/'
}

/** A new sign-in form. */
export const emptySignIn = (): SignInFormValues => ({ email: '', password: '' })

/** A new forgot password form. */
export const emptyForgotPassword = (): ForgotPasswordFormValues => ({ email: '' })

/** A new reset password form. */
export const emptyResetPassword = (): ResetPasswordFormValues => ({ newPassword: '', confirmPassword: '' })

/** The body of a reset: the token of the link and the two passwords exactly as typed (a password is never trimmed). */
export const toResetInput = (token: string, values: ResetPasswordFormValues): ResetPasswordInput => ({ token, newPassword: values.newPassword, confirmPassword: values.confirmPassword })
