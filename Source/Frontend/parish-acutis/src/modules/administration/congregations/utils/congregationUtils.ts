import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Congregation, CongregationFormValues, CongregationInput, Province, ProvinceFormValues, ProvinceInput, ProvinceRouteState } from '../types/Congregation.types'
import type { CongregationUserCreateInput, CongregationUserFormValues, CongregationUserRouteState, CongregationUserSummary, CongregationUserUpdateInput } from '../types/CongregationUser.types'
import { CONGREGATION_DIOCESAN, CONGREGATION_MEN } from '../validators/Congregation.validator'

/** The routes of the congregation screens (rule F-22): the list, the add and edit form, the add and edit province form and the add and edit portal user form (ids in `location.state`). */
export const CONGREGATION_PATHS = Object.freeze({
  list: '/congregations',
  add: '/add-congregation',
  edit: '/edit-congregation',
  addProvince: '/add-congregation-province',
  editProvince: '/edit-congregation-province',
  addUser: '/add-congregation-user',
  editUser: '/edit-congregation-user',
} as const)

/** The congregation types (the API's values). */
export const CONGREGATION_TYPE_OPTIONS = Object.freeze([{ value: '1', label: 'Men' }, { value: '2', label: 'Women' }] as const)

/** The canonical rights (the API's values). */
export const CONGREGATION_RIGHT_OPTIONS = Object.freeze([{ value: '1', label: 'Pontifical' }, { value: '2', label: 'Diocesan' }] as const)

/** The forms of a congregation (the API's values). */
export const CONGREGATION_FORM_OPTIONS = Object.freeze([{ value: '1', label: 'Religious Institute' }, { value: '2', label: 'Society Of Apostolic Life' }] as const)

/** Clerical or lay (men only). */
export const CONGREGATION_CLERICAL_OPTIONS = Object.freeze([{ value: 'true', label: 'Clerical' }, { value: 'false', label: 'Lay' }] as const)

/** The tabs of the congregation form page. */
export type CongregationTab = 'details' | 'provinces' | 'users'

/** The label of an option value, or `''` when the value is unknown. */
const labelOf = (options: readonly { value: string; label: string }[], value: number | null | undefined): string => options.find((option) => option.value === intToText(value))?.label ?? ''

/** The type of a list row as text ("Men" or "Women"). */
export const congregationTypeLabel = (value: number): string => labelOf(CONGREGATION_TYPE_OPTIONS, value)

/** The canonical right of a list row as text. */
export const canonicalRightLabel = (value: number): string => labelOf(CONGREGATION_RIGHT_OPTIONS, value)

/** The id a congregation screen received in `location.state`, or `undefined` when there is none or it is not a positive whole number. */
export const congregationIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}

/** The tab a congregation form page should open (the Provinces tab after a province was saved, the Users tab after a portal user was saved), from `location.state`. */
export const congregationTabFromState = (state: unknown): CongregationTab =>
  typeof state === 'object' && state !== null && 'tab' in state && (state.tab === 'provinces' || state.tab === 'users') ? state.tab : 'details'

/** The congregation and province a province form page received in `location.state`, or `undefined` when the congregation is missing. */
export const provinceStateFrom = (state: unknown): ProvinceRouteState | undefined => {
  if (typeof state !== 'object' || state === null || !('congregationId' in state)) return undefined
  const { congregationId } = state
  if (typeof congregationId !== 'number' || !Number.isSafeInteger(congregationId) || congregationId <= 0) return undefined
  return { congregationId, id: congregationIdFromState(state) }
}

/** The congregation, account id and list row a portal user form page received in `location.state`, or `undefined` when the congregation is missing; the row is
 * kept only when it is the row of that id. */
export const congregationUserStateFrom = (state: unknown): CongregationUserRouteState | undefined => {
  const route = provinceStateFrom(state)
  if (route === undefined || typeof state !== 'object' || state === null || !('user' in state)) return route
  const { user } = state
  const isRow = typeof user === 'object' && user !== null && 'id' in user && user.id === route.id
  return isRow ? { ...route, user: user as CongregationUserSummary } : route
}

/** A new portal user form: active, nothing else. */
export const emptyCongregationUser = (): CongregationUserFormValues => ({ firstName: '', lastName: '', email: '', provinceId: '', password: '', confirmPassword: '', isActive: true })

/** Fills the portal user edit form from the list row (the password fields stay empty: an edit does not change the password). */
export const toCongregationUserFormValues = (user: CongregationUserSummary): CongregationUserFormValues => ({
  firstName: user.firstName, lastName: user.lastName, email: user.email, provinceId: idToText(user.provinceId), password: '', confirmPassword: '', isActive: user.isActive,
})

/** The JSON body of a portal user save (`SaveUser` reads the passwords, `UpdateUser` the status). */
export const toCongregationUserInput = (v: CongregationUserFormValues): CongregationUserCreateInput & CongregationUserUpdateInput => ({
  firstName: v.firstName.trim(), lastName: v.lastName.trim(), email: v.email.trim(), provinceId: toPositiveInt(v.provinceId) ?? null, password: v.password, confirmPassword: v.confirmPassword, isActive: v.isActive,
})

/** A new congregation form: a men's congregation of pontifical right, a religious institute, active. */
export const emptyCongregation = (): CongregationFormValues => ({
  congregationType: CONGREGATION_MEN, name: '', abbreviation: '', canonicalRight: '1', instituteForm: '1', isClerical: '', homeDioceseId: '', founder: '', foundedPlace: '',
  foundedYear: '', charism: '', feastDay: '', generalateAddress: '', generalateCity: '', generalateCountryId: '', website: '', isActive: true, logo: [], removeLogo: false,
})

/** Fills the edit form from the API record. */
export const toCongregationFormValues = (c: Congregation): CongregationFormValues => ({
  congregationType: intToText(c.congregationType),
  name: c.name,
  abbreviation: c.abbreviation ?? '',
  canonicalRight: intToText(c.canonicalRight),
  instituteForm: intToText(c.instituteForm),
  isClerical: c.isClerical === null ? '' : String(c.isClerical),
  homeDioceseId: idToText(c.homeDioceseId),
  founder: c.founder ?? '',
  foundedPlace: c.foundedPlace ?? '',
  foundedYear: intToText(c.foundedYear),
  charism: c.charism ?? '',
  feastDay: c.feastDay ?? '',
  generalateAddress: c.generalateAddress ?? '',
  generalateCity: c.generalateCity ?? '',
  generalateCountryId: idToText(c.generalateCountryId),
  website: c.website ?? '',
  isActive: c.isActive,
  logo: [],
  removeLogo: false,
})

/** The JSON body of a save: Clerical or Lay only for men, the home diocese only for a congregation of diocesan right. */
export const toCongregationInput = (v: CongregationFormValues): CongregationInput => ({
  congregationType: toPositiveInt(v.congregationType) ?? 0,
  name: v.name.trim(),
  abbreviation: emptyToUndefined(v.abbreviation) ?? null,
  canonicalRight: toPositiveInt(v.canonicalRight) ?? 0,
  instituteForm: toPositiveInt(v.instituteForm) ?? 0,
  isClerical: v.congregationType === CONGREGATION_MEN && v.isClerical !== '' ? v.isClerical === 'true' : null,
  homeDioceseId: v.canonicalRight === CONGREGATION_DIOCESAN ? toPositiveInt(v.homeDioceseId) ?? null : null,
  founder: emptyToUndefined(v.founder) ?? null,
  foundedPlace: emptyToUndefined(v.foundedPlace) ?? null,
  foundedYear: toPositiveInt(v.foundedYear) ?? null,
  charism: emptyToUndefined(v.charism) ?? null,
  feastDay: emptyToUndefined(v.feastDay) ?? null,
  generalateAddress: emptyToUndefined(v.generalateAddress) ?? null,
  generalateCity: emptyToUndefined(v.generalateCity) ?? null,
  generalateCountryId: toPositiveInt(v.generalateCountryId) ?? null,
  website: emptyToUndefined(v.website) ?? null,
  isActive: v.isActive,
})

/** A new province form: active, nothing else. */
export const emptyProvince = (): ProvinceFormValues => ({
  name: '', addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '', provincialSuperior: '', email: '', phone: '', website: '', isActive: true,
})

/** Fills the province edit form from the API record. */
export const toProvinceFormValues = (p: Province): ProvinceFormValues => ({
  name: p.name,
  addressLine1: p.addressLine1 ?? '',
  addressLine2: p.addressLine2 ?? '',
  city: p.city ?? '',
  countryId: idToText(p.countryId),
  stateId: idToText(p.stateId),
  zipCode: formatUsZip(p.zipCode),
  provincialSuperior: p.provincialSuperior ?? '',
  email: p.email ?? '',
  phone: formatUsPhone(p.phone),
  website: p.website ?? '',
  isActive: p.isActive,
})

/** The JSON body of a province save (empty optional text as null). */
export const toProvinceInput = (v: ProvinceFormValues): ProvinceInput => ({
  name: v.name.trim(),
  addressLine1: emptyToUndefined(v.addressLine1) ?? null,
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: emptyToUndefined(v.city) ?? null,
  stateId: toPositiveInt(v.stateId) ?? null,
  zipCode: emptyToUndefined(v.zipCode) ?? null,
  countryId: toPositiveInt(v.countryId) ?? null,
  provincialSuperior: emptyToUndefined(v.provincialSuperior) ?? null,
  email: emptyToUndefined(v.email) ?? null,
  phone: emptyToUndefined(v.phone) ?? null,
  website: emptyToUndefined(v.website) ?? null,
  isActive: v.isActive,
})
