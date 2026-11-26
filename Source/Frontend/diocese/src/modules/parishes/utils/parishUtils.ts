import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { digitsOnly, formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { Gender, ParishClergyMember, ParishDetail, ParishFormValues, ParishImportResult, ParishInput, ParishLookup, ParishQuery, ParishStateOption, ParishSummary } from '../types/Parish.types'

/** Digits of a US phone number: a stored phone is shaped as `(999) 999-9999` only when it has exactly ten. */
const US_PHONE_DIGITS = 10

/** The routes of the parish screens (rule F-22): the list, the profile, and the add and edit form (the id travels in `location.state`). */
export const PARISH_PATHS = Object.freeze({
  list: '/parishes',
  profile: '/parish-profile',
  add: '/add-parish',
  edit: '/edit-parish',
  import: '/import-parish',
} as const)

/** The routes of the mission parish screens the parish pages open (the mission parish module owns them). */
export const PARISH_MISSION_PATHS = Object.freeze({ list: '/mission-parishes', add: '/add-mission-parish', edit: '/edit-mission-parish' } as const)

/** The clergy role ids of `dbo.Role`. */
export const CLERGY_ROLE = Object.freeze({ associatePastor: 11, assistantPastor: 12 } as const)

/** The choices of the administrator's gender; the values are what the API stores (0 male, 1 female). */
export const PARISH_GENDER_OPTIONS = Object.freeze([{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }] as const)

/** The id a parish screen received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const parishIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** Where a parish form returns after a save or a cancel: the page that opened it (`returnTo` and `returnId` in the state, the vicariate edit page) or the parish list. */
export interface ParishReturn {
  path: string
  state: { id: number } | undefined
}

/** Reads the return target from `location.state`; without one the form returns to the parish list. */
export const parishReturnFromState = (state: unknown): ParishReturn => {
  const value = typeof state === 'object' && state !== null ? (state as Record<string, unknown>) : {}
  const returnTo = typeof value.returnTo === 'string' && value.returnTo.startsWith('/') ? value.returnTo : PARISH_PATHS.list
  const returnId = typeof value.returnId === 'number' ? toPositiveInt(String(value.returnId)) : undefined
  return { path: returnTo, state: returnId === undefined ? undefined : { id: returnId } }
}

/** The list query from the table state: the page, the sort and the search. */
export const toParishQuery = (state: TableState): ParishQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A form list of the API as select options (the id as text). */
export const toSelectOptions = (list: readonly ParishLookup[]) => list.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The states of the chosen country as select options (a state belongs to one country; the API refuses the pair otherwise). */
export const toStateOptions = (states: readonly ParishStateOption[], countryId: string) =>
  toSelectOptions(states.filter((state) => idToText(state.countryId) === countryId))

/** The names of the clergy members of one role, on one line. */
export const clergyNames = (clergy: readonly ParishClergyMember[], roleId: number): string =>
  clergy.filter((member) => member.roleId === roleId).map((member) => member.name).join(', ')

/** The two address lines of a parish on one line for the list (`-` when both are empty). */
export const parishAddressLines = (parish: ParishSummary): string => joinFilled([parish.addressLine1, parish.addressLine2])

/** The state of a parish for the list (`-` when the parish has none: the state is optional). */
export const parishStateName = (parish: ParishSummary): string => joinFilled([parish.stateName])

/** A phone as the masked field shows it: `(555) 123-4567` for ten digits (the mask is applied only while typing, so a stored value is shaped here), else as stored. */
const toPhoneFieldValue = (phone: string | null | undefined): string => (digitsOnly(phone).length === US_PHONE_DIGITS ? formatUsPhone(phone) : (phone ?? '').trim())

/** The address of a parish on one line for the profile page. */
export const parishAddress = (detail: ParishDetail): string => {
  const { parish } = detail
  return joinFilled([parish.addressLine1, parish.addressLine2, parish.city, `${parish.stateName} ${parish.zipCode}`, parish.countryName])
}

/** A new form starts with today's dates, as the legacy form did. */
export const emptyParish = (): ParishFormValues => ({
  code: '', name: '', patron: '', startedOn: todayIsoDate(), establishedOn: todayIsoDate(), addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', history: '', notes: '', vicariateId: '', landmark: '', pastorId: '', associatePastorIds: [], assistantPastorIds: [],
  adminFirstName: '', adminLastName: '', adminGender: '', adminEmail: '', adminPassword: '', adminConfirmPassword: '',
})

/** The edit form of an existing parish; the password fields start empty (the API never sends a password). */
export const toFormValues = ({ parish, administrator }: ParishDetail): ParishFormValues => ({
  ...emptyParish(),
  code: parish.code,
  name: parish.name,
  patron: parish.patron,
  startedOn: isoDatePart(parish.startedOn),
  establishedOn: isoDatePart(parish.establishedOn),
  addressLine1: parish.addressLine1,
  addressLine2: parish.addressLine2 ?? '',
  city: parish.city,
  countryId: idToText(parish.countryId),
  stateId: idToText(parish.stateId),
  zipCode: parish.zipCode,
  mobile: toPhoneFieldValue(parish.mobile),
  landline: toPhoneFieldValue(parish.landline),
  email: parish.email,
  website: parish.website ?? '',
  history: parish.history ?? '',
  notes: parish.notes ?? '',
  vicariateId: idToText(parish.vicariateId),
  landmark: parish.landmark ?? '',
  pastorId: idToText(parish.pastorId),
  adminFirstName: administrator?.firstName ?? '',
  adminLastName: administrator?.lastName ?? '',
  adminGender: administrator?.gender === null || administrator?.gender === undefined ? '' : String(administrator.gender),
  adminEmail: administrator?.email ?? '',
})

/** The administrator gender the form holds (`'0'` or `'1'`, checked by the validator) as the API's value. */
const toGender = (value: string): Gender => (value === '1' ? 1 : 0)

/** The ids of a multi-select as numbers (a value that is not a positive whole number is left out). */
const toIdList = (values: readonly string[]): number[] => values.flatMap((value) => toPositiveInt(value) ?? [])

/** The body of an add or update call: the code and the clergy only on an add, the password only when typed. */
export const toInput = (v: ParishFormValues, isNew: boolean): ParishInput => ({
  name: v.name.trim(),
  patron: v.patron.trim(),
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId) ?? 0,
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  mobile: v.mobile.trim(),
  landline: emptyToUndefined(v.landline) ?? null,
  email: v.email.trim(),
  website: emptyToUndefined(v.website) ?? null,
  history: emptyToUndefined(v.history) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
  vicariateId: toPositiveInt(v.vicariateId) ?? null,
  landmark: emptyToUndefined(v.landmark) ?? null,
  adminFirstName: v.adminFirstName.trim(),
  adminLastName: v.adminLastName.trim(),
  adminGender: toGender(v.adminGender),
  adminEmail: v.adminEmail.trim(),
  adminPassword: v.adminPassword === '' ? null : v.adminPassword,
  adminConfirmPassword: v.adminConfirmPassword === '' ? null : v.adminConfirmPassword,
  ...(isNew
    ? { code: emptyToUndefined(v.code) ?? null, pastorId: toPositiveInt(v.pastorId) ?? null, associatePastorIds: toIdList(v.associatePastorIds), assistantPastorIds: toIdList(v.assistantPastorIds) }
    : {}),
})

/** The steps of the import page, in order (the legacy wording). */
export const PARISH_IMPORT_STEPS = Object.freeze(['Download Template', 'Upload Data', 'Validate Data', 'Save Data'] as const)

/** The name the downloaded import template is saved under. */
export const PARISH_IMPORT_TEMPLATE_FILE_NAME = 'ParishTemplate.xlsx'

/** The validation result a refused import answer carries (a 422 holds the same shape as the validation in its `resultData`), or `undefined` when the failure holds none. */
export const parishImportResultFromError = (error: unknown): ParishImportResult | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const { resultData } = error.body
  if (typeof resultData !== 'object' || resultData === null || !('rows' in resultData) || !('errors' in resultData)) return undefined
  return Array.isArray(resultData.rows) && Array.isArray(resultData.errors) ? (resultData as ParishImportResult) : undefined
}
