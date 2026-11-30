import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Country, RoleOption, State, User, UserCreateInput, UserFormValues, UserInput, UserRouteState, UserSummary, UserUpdateInput } from '../types/User.types'

/** The paths of the user screens (rule F-22): the list, the add form and the edit form (the id travels in `location.state`). */
export const USER_PATHS = Object.freeze({ list: '/user-details', add: '/add-user-details', edit: '/edit-user-details' } as const)

/** The options of the Gender radio group (0 male, 1 female). */
export const GENDER_OPTIONS: Option[] = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** The options of the Status radio group. */
export const STATUS_OPTIONS: Option[] = [{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }]

/** The user an edit was opened for, from `location.state`; `undefined` when the state is missing or holds no id. */
export const userIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state as UserRouteState
  return typeof id === 'number' && id > 0 ? id : undefined
}

/** The name of a user as the list shows it: `Last, First`. */
export const userFullName = (user: UserSummary): string => `${user.lastName}, ${user.firstName}`

/** A list of the API as select options (the id as text). */
export const countryOptions = (countries: Country[]): Option[] => countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName }))
export const stateOptions = (states: State[]): Option[] => states.map((state) => ({ value: idToText(state.stateId), label: state.stateName }))
export const roleOptions = (roles: RoleOption[]): Option[] => roles.map((role) => ({ value: idToText(role.roleId), label: role.roleName }))

/** A new form: Active (as the legacy form), the country chosen by the page (the legacy default was the United States) and nothing else. */
export const emptyUser = (countryId = ''): UserFormValues => ({
  firstName: '', middleName: '', lastName: '', gender: '', homePhone: '', cellPhone: '', officePhone: '', address1: '', address2: '', city: '',
  countryId, stateId: '', zipCode: '', email: '', roleId: '', isActive: 'true', password: '', confirmPassword: '', photo: [], removePhoto: false,
})

/** The Gender radio value of a stored gender (0 male, 1 female); empty for a user without a saved profile. */
const genderToText = (gender: User['gender']): string => (gender === null ? '' : gender === 1 ? '1' : '0')

/** Fills the edit form from the API record; a user without a saved profile has empty profile fields. */
export const toFormValues = (user: User, fallbackCountryId = ''): UserFormValues => ({
  firstName: user.firstName,
  middleName: user.middleName ?? '',
  lastName: user.lastName,
  gender: genderToText(user.gender),
  homePhone: formatUsPhone(user.homePhone),
  cellPhone: formatUsPhone(user.cellPhone),
  officePhone: formatUsPhone(user.officePhone),
  address1: user.address1 ?? '',
  address2: user.address2 ?? '',
  city: user.city ?? '',
  countryId: idToText(user.countryId) || fallbackCountryId,
  stateId: idToText(user.stateId),
  zipCode: formatUsZip(user.zipCode),
  email: user.email,
  roleId: idToText(user.roleId),
  isActive: user.isActive ? 'true' : 'false',
  password: '',
  confirmPassword: '',
  photo: [],
  removePhoto: false,
})

/** The typed fields both calls send (ids as numbers, empty optional text as null, the first chosen photo as a file). */
const toUserInput = (values: UserFormValues): UserInput => ({
  firstName: values.firstName.trim(),
  middleName: emptyToUndefined(values.middleName) ?? null,
  lastName: values.lastName.trim(),
  gender: values.gender === '1' ? 1 : 0,
  homePhone: emptyToUndefined(values.homePhone) ?? null,
  cellPhone: values.cellPhone.trim(),
  officePhone: values.officePhone.trim(),
  address1: values.address1.trim(),
  address2: emptyToUndefined(values.address2) ?? null,
  city: values.city.trim(),
  countryId: toPositiveInt(values.countryId) ?? 0,
  stateId: toPositiveInt(values.stateId) ?? null,
  zipCode: values.zipCode.trim(),
  email: values.email.trim(),
  roleId: toPositiveInt(values.roleId) ?? 0,
  isActive: values.isActive === 'true',
  photo: values.photo[0] ?? null,
})

/** The body of an add: the user and the password typed twice. */
export const toCreateInput = (values: UserFormValues): UserCreateInput => ({ ...toUserInput(values), password: values.password, confirmPassword: values.confirmPassword })

/** The body of an update: no password; `removePhoto` is ignored by the API when a new photo is sent. */
export const toUpdateInput = (values: UserFormValues): UserUpdateInput => ({ ...toUserInput(values), removePhoto: values.removePhoto })
