import type { ChangePasswordFormValues, ChangePasswordInput, ForgotPasswordFormValues, ResetPasswordFormValues, ResetPasswordInput } from '../types/Password.types'

/** The routes of the password screens (the reset link of the mail is `/reset-password?token=...`) and the pages they lead to. */
export const PASSWORD_PATHS = Object.freeze({
  forgot: '/forgot-password',
  reset: '/reset-password',
  change: '/change-password',
  login: '/login',
  home: '/',
} as const)

/** The name of the query parameter that carries the one-time token of the mail link. */
export const RESET_TOKEN_PARAM = 'token'

/** The one-time token of the reset link (`location.search`), or `''` when there is none. It is read once and kept in memory only: never logged, never stored. */
export const resetTokenFromSearch = (search: string): string => new URLSearchParams(search).get(RESET_TOKEN_PARAM)?.trim() ?? ''

/** A new forgot password form. */
export const emptyForgotPassword = (): ForgotPasswordFormValues => ({ email: '' })

/** A new reset password form. */
export const emptyResetPassword = (): ResetPasswordFormValues => ({ newPassword: '', confirmPassword: '' })

/** A new change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })

/** The body of a reset: the token of the link and the new password as the form validated it (the schema trims the spaces around a password, as at sign-in). */
export const toResetInput = (token: string, values: ResetPasswordFormValues): ResetPasswordInput => ({ token, newPassword: values.newPassword })

/** The body of a change: the two passwords as the form validated them, spaces around them already trimmed (the confirmation stays in the form). */
export const toChangePasswordInput = (values: ChangePasswordFormValues): ChangePasswordInput => ({ currentPassword: values.currentPassword, newPassword: values.newPassword })
