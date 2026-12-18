import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { formatPhoneDisplay, formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { Gender, ParishClergyMember, ParishDetail, ParishFormValues, ParishImportResult, ParishInput, ParishLookup, ParishOptions, ParishQuery, ParishStateOption, ParishSummary } from '../types/Parish.types'
import { fromStoredLandline, landlineText } from '../../diocese/utils/landlineStorage'
import { LANDLINE_DEFAULT_COUNTRY_CODE } from '../../diocese/validators/Diocese.validator'


/** The routes of the parish screens (rule F-22): the list, the profile, and the add and edit form (the id travels in `location.state`). */
export const PARISH_PATHS = Object.freeze({
  list: '/parishes',
  profile: '/parish-profile',
  add: '/add-parish',
  edit: '/edit-parish',
  import: '/import-parish',
} as const)

/** The clergy role ids of `dbo.Role` (a role 6 clergy row is a pastor who is not the parish priest). */
export const CLERGY_ROLE = Object.freeze({ pastor: 6, associatePastor: 11, assistantPastor: 12 } as const)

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

/**
 * The choices of a clergy control on an edit: the list of the form plus the people the parish already has that the list does not offer (a priest who is no longer active, or whose
 * role changed), so every saved priest is shown by name instead of a blank control.
 */
export const withSavedClergy = (list: readonly ParishLookup[], saved: readonly ParishLookup[]): ParishLookup[] => [...list, ...saved.filter((item) => !list.some((known) => known.id === item.id))]

/** The priests a parish already has: its parish priest and its clergy, with their names (empty when the parish is not loaded). */
export const savedClergyOf = (detail: ParishDetail | undefined): ParishLookup[] => {
  if (!detail) return []
  const priest = detail.parish.pastorId ? [{ id: detail.parish.pastorId, name: detail.parish.pastorName ?? '' }] : []
  return [...priest, ...detail.clergy.map((member) => ({ id: member.userId, name: member.name }))]
}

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

/** A phone as the masked field shows it, shaped from the stored value (see `formatPhoneDisplay`). */
export const toPhoneFieldValue = formatPhoneDisplay

/** The address of a parish on one line for the profile page. */
export const parishAddress = (detail: ParishDetail): string => {
  const { parish } = detail
  return joinFilled([parish.addressLine1, parish.addressLine2, parish.city, `${parish.stateName} ${parish.zipCode}`, parish.countryName])
}

/** A new form starts with today's dates, as the legacy form did. */
export const emptyParish = (): ParishFormValues => ({
  code: '', name: '', patron: '', startedOn: todayIsoDate(), establishedOn: todayIsoDate(), addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '',
  mobile: '', landlineCountryCode: LANDLINE_DEFAULT_COUNTRY_CODE, landline: '', email: '', website: '', history: '', notes: '', vicariateId: '', landmark: '', pastorId: '', pastorIds: [], associatePastorIds: [], assistantPastorIds: [],
  adminFirstName: '', adminLastName: '', adminGender: '', adminEmail: '', adminPassword: '', adminConfirmPassword: '',
})

/** The new-parish form made from the values the chat read, and the names the lists did not know (left empty in the form). */
export interface ParishPrefill {
  values: ParishFormValues
  unmatched: string[]
}

/** The values the AI chat read from a table the person pasted (`navigate(path, { state: { aiPrefill } })`), by form field name, text only; `undefined` when the state holds none. */
export const parishPrefillFromState = (state: unknown): Record<string, string> | undefined => {
  if (typeof state !== 'object' || state === null || !('aiPrefill' in state)) return undefined
  const { aiPrefill } = state
  if (typeof aiPrefill !== 'object' || aiPrefill === null) return undefined
  const entries = Object.entries(aiPrefill).filter((entry): entry is [string, string] => typeof entry[1] === 'string')
  return entries.length === 0 ? undefined : Object.fromEntries(entries)
}

/** The entry of a list whose name is the given name (case and surrounding spaces ignored), or `undefined`. */
const findByName = <T extends ParishLookup>(list: readonly T[], name: string | undefined): T | undefined => {
  const wanted = (name ?? '').trim().toLowerCase()
  return wanted === '' ? undefined : list.find((item) => item.name.trim().toLowerCase() === wanted)
}

/** The gender word of a pasted table as the form's radio value (`'0'` male, `'1'` female), or empty when it is neither. */
const prefillGender = (text: string | undefined): string => {
  const word = (text ?? '').trim().toLowerCase()
  if (word === 'male' || word === 'm') return '0'
  return word === 'female' || word === 'f' ? '1' : ''
}

/**
 * The new-parish form filled from the values the chat read: text fields as given (the phones masked, the dates as `yyyy-MM-dd`), the deanery, the parish priest, the state and the country found in the lists by their
 * names (the country follows the state, because a state belongs to one country). A name the lists do not know is left empty and returned in `unmatched`, so the person chooses it. The password is never part of it.
 */
export const toPrefilledFormValues = (prefill: Record<string, string>, options: ParishOptions): ParishPrefill => {
  const vicariate = findByName(options.vicariates, prefill.vicariateName)
  const pastor = findByName(options.freePastors, prefill.pastorName)
  const state = findByName(options.states, prefill.stateName)
  const country = findByName(options.countries, prefill.countryName)
  const unmatched = [
    prefill.vicariateName && !vicariate ? `Deanery: ${prefill.vicariateName}` : '',
    prefill.pastorName && !pastor ? `Parish Priest: ${prefill.pastorName}` : '',
    prefill.stateName && !state ? `State: ${prefill.stateName}` : '',
    prefill.countryName && !country ? `Country: ${prefill.countryName}` : '',
  ].filter((text) => text !== '')
  const base = emptyParish()
  return {
    unmatched,
    values: {
      ...base,
      code: prefill.code ?? '',
      name: prefill.name ?? '',
      patron: prefill.patron ?? '',
      startedOn: prefill.startedOn ?? base.startedOn,
      establishedOn: prefill.establishedOn ?? '',
      addressLine1: prefill.addressLine1 ?? '',
      addressLine2: prefill.addressLine2 ?? '',
      city: prefill.city ?? '',
      countryId: idToText(state?.countryId ?? country?.id),
      stateId: idToText(state?.id),
      zipCode: prefill.zipCode ?? '',
      mobile: formatUsPhone(prefill.mobile),
      landlineCountryCode: LANDLINE_DEFAULT_COUNTRY_CODE,
      landline: formatUsPhone(prefill.landline),
      email: prefill.email ?? '',
      website: prefill.website ?? '',
      vicariateId: idToText(vicariate?.id),
      pastorId: idToText(pastor?.id),
      adminFirstName: prefill.adminFirstName ?? '',
      adminLastName: prefill.adminLastName ?? '',
      adminGender: prefillGender(prefill.adminGender),
      adminEmail: prefill.adminEmail ?? '',
    },
  }
}

/** The ids of the clergy of one role, as text for a multi-select. */
const clergyIds = (clergy: readonly ParishClergyMember[], roleId: number): string[] => clergy.filter((member) => member.roleId === roleId).map((member) => idToText(member.userId))

/**
 * The edit form of an existing parish. The clergy and the administrator's name, gender and email are filled in so the form shows the same controls as an add; they are shown
 * for reference (disabled) and never sent, the update keeps them (the password is never sent by the API and stays empty).
 */
export const toFormValues = ({ parish, administrator, clergy }: ParishDetail): ParishFormValues => ({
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
  zipCode: formatUsZip(parish.zipCode),
  mobile: toPhoneFieldValue(parish.mobile),
  landlineCountryCode: fromStoredLandline(parish.landline).code,
  landline: fromStoredLandline(parish.landline).number,
  email: parish.email,
  website: parish.website ?? '',
  history: parish.history ?? '',
  notes: parish.notes ?? '',
  vicariateId: idToText(parish.vicariateId),
  landmark: parish.landmark ?? '',
  pastorId: idToText(parish.pastorId),
  pastorIds: clergyIds(clergy, CLERGY_ROLE.pastor),
  associatePastorIds: clergyIds(clergy, CLERGY_ROLE.associatePastor),
  assistantPastorIds: clergyIds(clergy, CLERGY_ROLE.assistantPastor),
  adminFirstName: administrator?.firstName ?? '',
  adminLastName: administrator?.lastName ?? '',
  adminGender: String(administrator?.gender ?? ''),
  adminEmail: administrator?.email ?? '',
})

/** The administrator gender the form holds (`'0'` or `'1'`, checked by the validator) as the API's value. */
const toGender = (value: string): Gender => (value === '1' ? 1 : 0)

/** The ids of a multi-select as numbers (a value that is not a positive whole number is left out). */
const toIdList = (values: readonly string[]): number[] => values.flatMap((value) => toPositiveInt(value) ?? [])

/** The body of an add or update call: the code, the clergy and the administrator account only on an add (an update keeps the account). */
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
  landline: emptyToUndefined(landlineText(v.landlineCountryCode, v.landline)) ?? null,
  email: v.email.trim(),
  website: emptyToUndefined(v.website) ?? null,
  history: emptyToUndefined(v.history) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
  vicariateId: toPositiveInt(v.vicariateId) ?? null,
  landmark: emptyToUndefined(v.landmark) ?? null,
  ...(isNew
    ? {
        code: emptyToUndefined(v.code) ?? null,
        pastorId: toPositiveInt(v.pastorId) ?? null,
        pastorIds: toIdList(v.pastorIds),
        associatePastorIds: toIdList(v.associatePastorIds),
        assistantPastorIds: toIdList(v.assistantPastorIds),
        adminFirstName: v.adminFirstName.trim(),
        adminLastName: v.adminLastName.trim(),
        adminGender: toGender(v.adminGender),
        adminEmail: v.adminEmail.trim(),
        adminPassword: v.adminPassword,
        adminConfirmPassword: v.adminConfirmPassword,
      }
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
