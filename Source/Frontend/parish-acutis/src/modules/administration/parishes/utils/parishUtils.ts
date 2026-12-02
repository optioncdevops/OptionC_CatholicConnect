import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { LoginTransfer, Parish, ParishAdminGender, ParishCustomersType, ParishSummary, ParishCreateInput, ParishFormValues, ParishInput, ParishUpdateInput } from '../types/Parish.types'
import { PARISH_UNITED_STATES_COUNTRY_ID } from '../validators/Parish.validator'

/** The routes of the Parish module (rule F-22); the list path is also the route of the menu entry that `useFeatureAccess` reads. */
export const PARISH_PATHS = Object.freeze({
  list: '/parish-details',
  add: '/add-parish-details',
  edit: '/edit-parish-details',
  users: '/parish-users',
} as const)

/** The two genders of the administrator, as the radio group lists them (the value is the API's 0 / 1). */
export const PARISH_GENDER_OPTIONS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** The categories of a parish (Customers Type); the values are what the API stores (1 to 4). */
export const PARISH_CUSTOMERS_TYPE_OPTIONS = Object.freeze([
  { value: '1', label: 'Active Customers' },
  { value: '2', label: 'Non-Customers' },
  { value: '3', label: 'Former Customers' },
  { value: '4', label: 'Temporarily Closed' },
] as const)

/** The Customers Type the add form starts with: Active Customers. */
export const PARISH_DEFAULT_CUSTOMERS_TYPE = '1'

/** The text of a Customers Type for a grid cell. */
export const parishCustomersTypeLabel = (customersType: ParishCustomersType): string => PARISH_CUSTOMERS_TYPE_OPTIONS.find((option) => option.value === String(customersType))?.label ?? ''

/** True for a parish that is temporarily closed (Customers Type 4): the grids show it as Inactive. */
export const isParishInactive = (customersType: ParishCustomersType): boolean => customersType === 4

/** The status a grid shows: a parish that is temporarily closed is Inactive, every other one is Active. */
export const parishStatusLabel = (customersType: ParishCustomersType): string => (isParishInactive(customersType) ? 'Inactive' : 'Active')

/** The address of a list row on one line: line 1, line 2 and city, without the empty parts. */
export const parishAddress = (parish: ParishSummary): string => [parish.addressLine1, parish.addressLine2, parish.city].filter((part) => part).join(', ')

/** The id a screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
/** The path of the auto-login page of the Parish portal, used when the API sends only the address of the portal. */
const AUTO_LOGIN_PATH = '/auto-login'

/**
 * The address the new tab opens: the portal address of the API with the transfer id in the query string (`?transferId=`). An address that is only the
 * portal root gets the `/auto-login` page of the Parish portal; an address with a path is used as it is. An address that is not a URL is returned unchanged
 * (the shared `openInNewTab` then refuses it).
 */
export const toAutoLoginUrl = (transfer: LoginTransfer): string => {
  try {
    const url = new URL(transfer.portalUrl)
    if (url.pathname === '/') url.pathname = AUTO_LOGIN_PATH
    url.searchParams.set('transferId', transfer.transferId)
    return url.href
  } catch {
    return transfer.portalUrl
  }
}

export const parishIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** A new form: the United States chosen as the country (the legacy default); the dates stay empty (they are optional); the category is Active Customers. */
export const emptyParish = (): ParishFormValues => ({
  dioceseId: '', code: '', name: '', patron: '', startedOn: '', establishedOn: '', addressLine1: '', addressLine2: '', city: '', countryId: PARISH_UNITED_STATES_COUNTRY_ID, stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', isMemberRegistrationEnabled: false, customersType: PARISH_DEFAULT_CUSTOMERS_TYPE, parishPriest: '', adminFirstName: '', adminLastName: '', adminGender: '', adminEmail: '',
  password: '', confirmPassword: '', pastorId: '', pastorIds: [], associatePastorIds: [], assistantPastorIds: [], logo: [], removeLogo: false,
})

/** Fills the edit form from the API record; the administrator fields stay empty (an edit neither shows nor sends the account) and the clergy fields are unused on an edit. */
export const toFormValues = (parish: Parish): ParishFormValues => ({
  dioceseId: String(parish.dioceseId),
  code: parish.code,
  name: parish.name,
  patron: parish.patron,
  startedOn: isoDatePart(parish.startedOn),
  establishedOn: isoDatePart(parish.establishedOn),
  addressLine1: parish.addressLine1,
  addressLine2: parish.addressLine2 ?? '',
  city: parish.city,
  countryId: String(parish.countryId),
  stateId: idToText(parish.stateId),
  zipCode: formatUsZip(parish.zipCode),
  mobile: formatUsPhone(parish.mobile),
  landline: formatUsPhone(parish.landline),
  email: parish.email,
  website: parish.website ?? '',
  isMemberRegistrationEnabled: parish.isMemberRegistrationEnabled,
  customersType: String(parish.customersType),
  parishPriest: parish.parishPriest ?? '',
  adminFirstName: '',
  adminLastName: '',
  adminGender: '',
  adminEmail: '',
  password: '',
  confirmPassword: '',
  pastorId: '',
  pastorIds: [],
  associatePastorIds: [],
  assistantPastorIds: [],
  logo: [],
  removeLogo: false,
})

/** The id a select holds as a number; zero when it holds none (the schema has already required it). */
const toId = (value: string): number => toPositiveInt(value) ?? 0

/** The gender the radio group holds (`'1'` female) as the API's 0 / 1; the schema has already required one of the two. */
const toGender = (value: string): ParishAdminGender => (value === '1' ? 1 : 0)

/** The ids of a multi select as numbers (a value that is not an id is left out). */
const toIds = (values: string[]): number[] => values.flatMap((value) => toPositiveInt(value) ?? [])

/** The typed fields both calls send (ids as numbers, empty optional text as null, the first chosen logo as a file). */
const toParishInput = (v: ParishFormValues): ParishInput => ({
  code: v.code.trim(),
  name: v.name.trim(),
  patron: v.patron.trim(),
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: v.city.trim(),
  countryId: toId(v.countryId),
  stateId: toPositiveInt(v.stateId) ?? null,
  zipCode: v.zipCode.trim(),
  mobile: v.mobile.trim(),
  landline: emptyToUndefined(v.landline) ?? null,
  email: v.email.trim(),
  website: emptyToUndefined(v.website) ?? null,
  isMemberRegistrationEnabled: v.isMemberRegistrationEnabled,
  customersType: toId(v.customersType) as ParishCustomersType,
  parishPriest: emptyToUndefined(v.parishPriest) ?? null,
  logo: v.logo[0] ?? null,
})

/** The body of an add: the diocese, the optional parish priest, pastors and clergy, and the administrator account with the password typed twice. */
export const toCreateInput = (v: ParishFormValues): ParishCreateInput => ({
  ...toParishInput(v),
  dioceseId: toId(v.dioceseId),
  pastorId: toPositiveInt(v.pastorId) ?? null,
  pastorIds: toIds(v.pastorIds),
  associatePastorIds: toIds(v.associatePastorIds),
  assistantPastorIds: toIds(v.assistantPastorIds),
  adminFirstName: v.adminFirstName.trim(),
  adminLastName: v.adminLastName.trim(),
  adminGender: toGender(v.adminGender),
  adminEmail: v.adminEmail.trim(),
  password: v.password,
  confirmPassword: v.confirmPassword,
})

/** The body of an update: the parish without any administrator value (the API keeps the account); `removeLogo` is ignored by the API when a new logo is sent. */
export const toUpdateInput = (v: ParishFormValues): ParishUpdateInput => ({ ...toParishInput(v), removeLogo: v.removeLogo })
