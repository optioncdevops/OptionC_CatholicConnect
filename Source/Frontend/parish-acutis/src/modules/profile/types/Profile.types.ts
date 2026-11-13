/** The change password form (`Authentication/ChangePassword`). */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form: the same three texts the API receives. */
export type ChangePasswordFormValues = ChangePasswordInput

/** The signed-in user's own details as the API answers them (`Authentication/GetProfile`): the contact data of the user form, read-only; an unset value is `null`. */
export interface ProfileDetails {
  firstName: string
  middleName: string | null
  lastName: string
  /** 0 male, 1 female, `null` when not set. */
  gender: 0 | 1 | null
  email: string
  roleName: string
  homePhone: string | null
  cellPhone: string | null
  officePhone: string | null
  address1: string | null
  address2: string | null
  city: string | null
  stateName: string | null
  countryName: string | null
  zipCode: string | null
  hasPhoto: boolean
}
