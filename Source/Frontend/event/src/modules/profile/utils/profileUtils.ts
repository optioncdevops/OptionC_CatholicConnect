import type { ChangePasswordFormValues } from '../types/Profile.types'

/** An empty change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })
