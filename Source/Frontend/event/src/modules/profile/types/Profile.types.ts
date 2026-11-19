/** The change password form (`Authentication/ChangePassword`): the same three texts the API receives. */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form. */
export type ChangePasswordFormValues = ChangePasswordInput
