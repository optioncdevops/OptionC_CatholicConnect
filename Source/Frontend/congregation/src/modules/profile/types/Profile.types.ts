/** The body of `CongregationAuthentication/ChangePassword`. */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form: the same three texts the API receives. */
export type ChangePasswordFormValues = ChangePasswordInput

/**
 * The signed-in user's own details (`CongregationAuthentication/GetProfile`, assumed to answer the `user` object of the sign-in): `role` 1 Provincial, 2 Local
 * Superior; the province is `null` for a congregation without provinces, the house is set for a Local Superior only.
 */
export interface ProfileDetails {
  userId: number
  firstName: string
  lastName: string
  email: string
  role: number
  congregationId: number
  congregationName: string
  congregationType: number
  provinceId: number | null
  provinceName: string | null
  houseId: number | null
  houseName: string | null
}
