/** The signed-in user's own details (`Profile/GetProfile`): portal role 1 Institution Admin, 2 Staff; the job role is the staff row's, when it has one. */
export interface ProfileDetails {
  userId: number
  firstName: string
  lastName: string
  email: string
  portalRole: number
  roleName: string
  institutionId: number
  institutionName: string
  jobRoleName: string | null
  lastSignInAt: string | null
}

/** The body of `Profile/UpdateProfile`: only the names (the e-mail is read only). */
export interface ProfileInput {
  firstName: string
  lastName: string
}

/** The values of the My Profile form: the names, and the e-mail shown read only. */
export interface ProfileFormValues extends ProfileInput {
  email: string
}

/** The body of `Authentication/ChangePassword`. */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form: the same three texts the API receives. */
export type ChangePasswordFormValues = ChangePasswordInput
