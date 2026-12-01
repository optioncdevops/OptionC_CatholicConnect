import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { StaffUser, UserCreateInput, UserFormState, UserFormValues, UserQuery, UserRoleOption, UserUpdateInput } from '../types/User.types'

/** The address of the Users list. */
export const USER_LIST_PATH = '/users'

/** The edit identity of the router state: the user id, or `undefined` for an add. */
export const toUserFormState = (state: unknown): UserFormState => {
  const value = state as Partial<UserFormState> | null | undefined
  return { id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the list from the table state. */
export const toUserQuery = (state: TableState): UserQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The full name of a user: first name and last name. */
export const userName = (user: StaffUser): string => joinFilled([user.firstName, user.lastName], ' ')

/** A new user form: nothing typed. */
export const emptyUser = (): UserFormValues => ({ firstName: '', lastName: '', email: '', phone: '', roleId: '', password: '', confirmPassword: '' })

/** The Role pick list options from the roles the API lists. */
export const toRoleOptions = (roles: readonly UserRoleOption[]): Option[] => roles.map((role) => ({ value: intToText(role.roleId), label: role.roleName }))

/** Fills the edit form from the API user (the password fields stay empty: they are not part of an edit). */
export const toFormValues = (user: StaffUser): UserFormValues => ({
  firstName: user.firstName,
  lastName: user.lastName,
  email: user.email,
  phone: formatUsPhone(user.phone),
  roleId: idToText(user.roleId),
  password: '',
  confirmPassword: '',
})

/** The body of an add. */
export const toCreateInput = (values: UserFormValues): UserCreateInput => ({
  firstName: values.firstName.trim(),
  lastName: emptyToUndefined(values.lastName) ?? null,
  phone: emptyToUndefined(values.phone) ?? null,
  roleId: toPositiveInt(values.roleId) ?? 0,
  email: values.email.trim(),
  password: values.password,
})

/** The body of an update: the name, the phone and the role. */
export const toUpdateInput = (values: UserFormValues): UserUpdateInput => ({
  firstName: values.firstName.trim(),
  lastName: emptyToUndefined(values.lastName) ?? null,
  phone: emptyToUndefined(values.phone) ?? null,
  roleId: toPositiveInt(values.roleId) ?? 0,
})
