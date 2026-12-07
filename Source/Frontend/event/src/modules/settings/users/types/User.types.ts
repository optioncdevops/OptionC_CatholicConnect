import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * One staff user of the organisation (`UserResult`): an Event Manager account. `isHomeOrganization` is false for an account that belongs to another organisation and is
 * only a member here (read only); `isCurrentUser` marks the signed-in user, who cannot delete himself. No password, encrypted or not, is ever returned.
 */
export interface StaffUser {
  userId: number
  firstName: string
  lastName: string
  email: string
  phone: string
  isHomeOrganization: boolean
  /** The name of the organisation the account belongs to (empty when not returned). */
  organizationName: string
  isCurrentUser: boolean
  createdDate: string
  roleId: number
  roleName: string
}

/** The query of the list: the page, sort (`firstName`, `lastName` (default), `email`, `phone`, `roleName`, `createdDate`) and search. */
export type UserQuery = PageQuery

/** The body of `User/SaveUser`: the name, the phone, the role, the e-mail (the sign-in name) and the first password. */
export interface UserCreateInput {
  firstName: string
  lastName: string | null
  phone: string | null
  roleId: number
  email: string
  password: string
}

/** The body of `User/UpdateUser`: the name, the phone and the role; the user id travels in the query string and the e-mail never changes. */
export interface UserUpdateInput {
  firstName: string
  lastName: string | null
  phone: string | null
  roleId: number
}

/** The body of `User/SetUserPassword`; the user id travels in the query string. */
export interface UserPasswordInput {
  password: string
}

/** The values of the user form; the e-mail, the password and its confirmation are used by an add only. */
export interface UserFormValues {
  firstName: string
  lastName: string
  email: string
  phone: string
  roleId: string
  password: string
  confirmPassword: string
}

/** The values of the Set Password dialog. */
export interface UserPasswordFormValues {
  password: string
  confirmPassword: string
}

/** The edit identity in the router state of `/add-user` (none) and `/edit-user` (the user). */
export interface UserFormState {
  id?: number
}

/** One role of the organisation for the Role pick list (`RoleOptionResult`, `Role\/GetRoleOptions`). */
export interface UserRoleOption {
  roleId: number
  roleName: string
}
