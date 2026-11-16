/** The body of `Authentication/ForgotPassword`: the e-mail of the account (the answer never says whether it exists). */
export interface ForgotPasswordInput {
  email: string
}

/** The body of `Authentication/ResetPassword`: the one-time token of the mail link and the new password. */
export interface ResetPasswordInput {
  token: string
  newPassword: string
}

/** The body of `Authentication/ChangePassword`: the current password (checked by the API) and the new one. */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
}

/** The values of the forgot password form. */
export interface ForgotPasswordFormValues {
  email: string
}

/** The values of the reset password form (the token is not a form field: it comes from the link). */
export interface ResetPasswordFormValues {
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form. */
export interface ChangePasswordFormValues {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}
