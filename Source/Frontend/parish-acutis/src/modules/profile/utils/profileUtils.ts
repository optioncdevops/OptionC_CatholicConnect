import type { ChangePasswordFormValues, SessionAnswer } from '../types/Profile.types'

/** An empty change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })

/** The full name of the signed-in user as the session answers it. */
export const sessionFullName = (user: SessionAnswer['user']): string => `${user.firstName} ${user.lastName}`.trim()
