/** The change password form (`Authentication/ChangePassword`). */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form: the same three texts the API receives. */
export type ChangePasswordFormValues = ChangePasswordInput

/** The signed-in user as the session call answers (`Authentication/GetSession`). */
export interface SessionAnswer {
  user: { userId: number; email: string; firstName: string; lastName: string; roleId: number; roleName: string }
  roles: { roleId: number; roleName: string }[]
}
