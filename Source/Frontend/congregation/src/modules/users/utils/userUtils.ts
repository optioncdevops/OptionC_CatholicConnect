import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { PortalUser, PortalUserFormValues, PortalUserInput, PortalUserQuery, UserHouseOption } from '../types/User.types'

/** The routes of the module; the user id travels in `location.state` (rule F-22). */
export const USER_PATHS = Object.freeze({
  list: '/users',
  add: '/add-user',
  edit: '/edit-user',
} as const)

/** The user id a screen received in `location.state` (`{ id }`), or `undefined`. */
export const userIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The portal roles (README 10.2). */
export const USER_ROLE_OPTIONS = Object.freeze([{ value: '1', label: 'Provincial' }, { value: '2', label: 'Local Superior' }] as const)

/** The Local Superior role: the only role a Provincial invites and manages (Acutis manages the Provincials). */
export const USER_ROLE_LOCAL_SUPERIOR = 2

/** The Status filter. */
export const USER_STATUS_OPTIONS = Object.freeze([{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }] as const)

/** The text of a code ('' for a code the list does not know). */
export const statusText = (options: readonly { value: string; label: string }[], code: number): string => options.find((option) => option.value === String(code))?.label ?? ''

/** The display name of a user ("First Last"). */
export const userName = (user: { firstName: string; lastName: string }): string => joinFilled([user.firstName, user.lastName], ' ')

/** Houses as select options. */
export const toHouseOptions = (houses: readonly UserHouseOption[]) => houses.map((house) => ({ value: String(house.id), label: house.name }))

/** The query of the list. */
export const toUserQuery = (state: TableState, role: string | null, active: string | null): PortalUserQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  role: toPositiveInt(role),
  isActive: active === null ? undefined : active === 'true',
})

/** The empty invite form. */
export const EMPTY_USER: PortalUserFormValues = Object.freeze({ firstName: '', lastName: '', email: '', houseId: '' })

/** The form from the API row. */
export const toUserFormValues = (user: PortalUser): PortalUserFormValues => ({ firstName: user.firstName, lastName: user.lastName, email: user.email, houseId: idToText(user.houseId) })

/** The body of a save. */
export const toUserInput = (values: PortalUserFormValues): PortalUserInput => ({
  firstName: values.firstName.trim(),
  lastName: values.lastName.trim(),
  email: values.email.trim(),
  houseId: toPositiveInt(values.houseId) ?? 0,
})
