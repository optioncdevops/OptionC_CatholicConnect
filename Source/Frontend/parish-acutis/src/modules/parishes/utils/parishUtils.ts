import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { LoginTransfer, Parish, ParishAdminGender, ParishCreateInput, ParishFormValues, ParishInput, ParishUpdateInput } from '../types/Parish.types'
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

/** A new form: the United States chosen as the country (the legacy default); the dates stay empty (the user must choose them). */
export const emptyParish = (): ParishFormValues => ({
  dioceseId: '', code: '', name: '', patron: '', startedOn: '', establishedOn: '', addressLine1: '', addressLine2: '', city: '', countryId: PARISH_UNITED_STATES_COUNTRY_ID, stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', isMemberRegistrationEnabled: false, adminFirstName: '', adminLastName: '', adminGender: '', adminEmail: '',
  password: '', confirmPassword: '', pastorId: '', associatePastorIds: [], assistantPastorIds: [], logo: [], removeLogo: false,
})

/** Fills the edit form from the API record; the password fields stay empty (the API never returns a password) and the clergy fields are unused on an edit. */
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
  zipCode: parish.zipCode,
  mobile: parish.mobile,
  landline: parish.landline ?? '',
  email: parish.email,
  website: parish.website ?? '',
  isMemberRegistrationEnabled: parish.isMemberRegistrationEnabled,
  adminFirstName: parish.adminFirstName ?? '',
  adminLastName: parish.adminLastName ?? '',
  adminGender: parish.adminGender === null ? '' : String(parish.adminGender),
  adminEmail: parish.adminEmail ?? '',
  password: '',
  confirmPassword: '',
  pastorId: '',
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
  adminFirstName: v.adminFirstName.trim(),
  adminLastName: v.adminLastName.trim(),
  adminGender: toGender(v.adminGender),
  adminEmail: v.adminEmail.trim(),
  logo: v.logo[0] ?? null,
})

/** The body of an add: the diocese, the optional pastor and clergy, and the administrator's password typed twice. */
export const toCreateInput = (v: ParishFormValues): ParishCreateInput => ({
  ...toParishInput(v),
  dioceseId: toId(v.dioceseId),
  pastorId: toPositiveInt(v.pastorId) ?? null,
  associatePastorIds: toIds(v.associatePastorIds),
  assistantPastorIds: toIds(v.assistantPastorIds),
  password: v.password,
  confirmPassword: v.confirmPassword,
})

/** The body of an update: the password pair only when a new password was typed; `removeLogo` is ignored by the API when a new logo is sent. */
export const toUpdateInput = (v: ParishFormValues): ParishUpdateInput => ({
  ...toParishInput(v),
  password: v.password === '' ? null : v.password,
  confirmPassword: v.password === '' ? null : v.confirmPassword,
  removeLogo: v.removeLogo,
})
