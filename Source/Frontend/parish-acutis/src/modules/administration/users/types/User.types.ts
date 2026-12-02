/** A row of the user list (`User/GetUsers`): no password, hash or address is ever in a row. */
export interface UserSummary {
  userId: number
  firstName: string
  lastName: string
  email: string
  roleId: number
  roleName: string
  isActive: boolean
  /** The work phone; null for a user whose profile was never saved. */
  officePhone: string | null
  /** When the user last signed in (UTC, sent without `Z`); null for a user who never signed in. */
  lastLoginOn: string | null
}

/** Gender as the API stores it: 0 male, 1 female. */
export type Gender = 0 | 1

/** One user with the profile (`User/GetUser`); the profile fields are null for a user without a saved profile. */
export interface User extends UserSummary {
  middleName: string | null
  gender: Gender | null
  homePhone: string | null
  cellPhone: string | null
  address1: string | null
  address2: string | null
  city: string | null
  stateId: number | null
  countryId: number | null
  zipCode: string | null
  hasPhoto: boolean
}

/** A role of the Role select (`User/GetRoles`). */
export interface RoleOption {
  roleId: number
  roleName: string
}

/** A country of the Country select (`Lookup/GetCountries`); `hasStates` says whether the State select is required. */
export interface Country {
  countryId: number
  countryName: string
  countryCode: string | null
  hasStates: boolean
}

/** A state of a country (`Lookup/GetStates`). */
export interface State {
  stateId: number
  stateName: string
  stateCode: string | null
}

/** The fields of the add and edit user forms, typed; the service sends them as multipart form data (empty optional values are left out). */
export interface UserInput {
  firstName: string
  middleName: string | null
  lastName: string
  gender: Gender
  homePhone: string | null
  cellPhone: string
  officePhone: string
  address1: string
  address2: string | null
  city: string
  countryId: number
  stateId: number | null
  zipCode: string
  email: string
  roleId: number
  isActive: boolean
  /** A new photo (PNG or JPEG, at most 1 MB), or null to leave the photo as it is. */
  photo: File | null
}

/** The add form: the user and the password typed twice. */
export interface UserCreateInput extends UserInput {
  password: string
  confirmPassword: string
}

/** The edit form: the user (the password is not changed here) and whether to remove the current photo. */
export interface UserUpdateInput extends UserInput {
  removePhoto: boolean
}

/** What the edit route receives in `location.state` (rule F-22). */
export interface UserRouteState {
  id: number
}

/** The values of the user form: every select and radio holds text, the photo is the list of chosen files (none or one). */
export interface UserFormValues {
  firstName: string
  middleName: string
  lastName: string
  gender: string
  homePhone: string
  cellPhone: string
  officePhone: string
  address1: string
  address2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  email: string
  roleId: string
  isActive: string
  password: string
  confirmPassword: string
  photo: File[]
  removePhoto: boolean
}

/** The values of the Change Password dialog of the user grid. */
export interface UserPasswordValues {
  newPassword: string
  confirmPassword: string
}

/** The body of `User/UpdateUserStatus`: the account and the state it gets (true activates, false deactivates). */
export interface UserStatusInput {
  id: number
  isActive: boolean
}

/** The body of `User/ResetUserPassword`: the account and the new password typed twice. */
export interface UserPasswordInput {
  id: number
  newPassword: string
  confirmPassword: string
}
