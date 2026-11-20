/** The values of the sign-in form (the body of `CongregationAuthentication/SignIn`). */
export interface SignInFormValues {
  email: string
  password: string
}

/** The body of `CongregationAuthentication/ForgotPassword`: the e-mail of the account (the answer never says whether it exists). */
export interface ForgotPasswordInput {
  email: string
}

/** The body of `CongregationAuthentication/ResetPassword`: the one-time token of the mail link and the new password typed twice. */
export interface ResetPasswordInput {
  token: string
  newPassword: string
  confirmPassword: string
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
