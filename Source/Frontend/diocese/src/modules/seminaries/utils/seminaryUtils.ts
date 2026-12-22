import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { SeminaryCreateInput, SeminaryDetail, SeminaryFormValues, SeminaryCountryOption, SeminaryInput, SeminaryOption, SeminaryStateOption } from '../types/Seminary.types'
import { SEMINARY_STAGE_MINOR_PATHWAY, SEMINARY_TYPE_MINOR, SEMINARY_TYPE_RELIGIOUS, SEMINARY_UNITED_STATES_COUNTRY_ID } from '../validators/Seminary.validator'

/** The routes of the seminary screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const SEMINARY_PATHS = Object.freeze({
  list: '/seminaries',
  add: '/add-seminary',
  edit: '/edit-seminary',
} as const)

/** The seminary types (URD 7.1: only these three), the value is the API code as text. */
export const SEMINARY_TYPE_OPTIONS = Object.freeze([
  { value: '1', label: 'Minor Seminary' },
  { value: '2', label: 'Major Seminary' },
  { value: '3', label: 'Religious Seminary' },
] as const)

/** The types a diocese may own (a Religious Seminary is owned only by a Congregation): the choices of the form. */
export const DIOCESE_SEMINARY_TYPE_OPTIONS = SEMINARY_TYPE_OPTIONS.filter((option) => option.value !== SEMINARY_TYPE_RELIGIOUS)

/** The four PPF stages a Major or Religious Seminary offers. */
export const SEMINARY_PPF_STAGE_OPTIONS = Object.freeze([
  { value: '1', label: 'Propaedeutic' },
  { value: '2', label: 'Discipleship' },
  { value: '3', label: 'Configuration' },
  { value: '4', label: 'Vocational Synthesis' },
] as const)

/** The only pathway a Minor Seminary offers (not a PPF stage). */
export const SEMINARY_MINOR_STAGE_OPTIONS = Object.freeze([{ value: SEMINARY_STAGE_MINOR_PATHWAY, label: 'Minor Seminary Pathway (Grades 9-12)' }] as const)

/** The stage choices of the chosen type. */
export const stageOptionsFor = (seminaryType: string) => (seminaryType === SEMINARY_TYPE_MINOR ? [...SEMINARY_MINOR_STAGE_OPTIONS] : [...SEMINARY_PPF_STAGE_OPTIONS])

/** The id an edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const seminaryIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query of the seminary grid from the table state: the page, the sort (a column key the API whitelists) and the search. */
export const toSeminaryQuery = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The text of the Type column for the API code (`''` for a code the form does not know). */
export const seminaryTypeLabel = (seminaryType: number): string => SEMINARY_TYPE_OPTIONS.find((option) => option.value === String(seminaryType))?.label ?? ''

/** The text of the Status column. */
export const seminaryStatusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** The choices of a select built from an API list. */
export const toSelectOptions = (items: readonly SeminaryOption[] | undefined) => (items ?? []).map((item) => ({ value: String(item.id), label: item.name }))

/** The label of one country, "Name (Code)" (for example "United States (US)"), or the name alone when the country has no code; the select's search matches both. */
export const countryOptionLabel = (country: SeminaryCountryOption) => (country.code?.trim() ? `${country.name} (${country.code.trim()})` : country.name)

/** The Country select options, labelled by `countryOptionLabel`. */
export const toCountryOptions = (countries: readonly SeminaryCountryOption[] | undefined) => (countries ?? []).map((country) => ({ value: String(country.id), label: countryOptionLabel(country) }))

/** The states of the chosen country (all states while no country is chosen). */
export const statesOfCountry = (states: readonly SeminaryStateOption[] | undefined, countryId: string) =>
  toSelectOptions((states ?? []).filter((state) => countryId === '' || String(state.countryId) === countryId))

/** A new form: empty, standing in the owner diocese when the signed-in account has one, with the United States as the country. */
export const emptySeminary = (ownerDioceseId?: number): SeminaryFormValues => ({
  name: '', seminaryType: '', stageIds: [], locatedInDioceseId: idToText(ownerDioceseId), addressLine1: '', addressLine2: '', city: '',
  county: '', stateId: '', zipCode: '', countryId: SEMINARY_UNITED_STATES_COUNTRY_ID, phone: '', fax: '', email: '', website: '', adminFirstName: '', adminLastName: '', adminEmail: '', adminMobile: '', adminPassword: '',
  confirmPassword: '',
})

/** Fills the edit form from the API record: the ids become the text of the selects, the Administrator is shown read only. */
export const toFormValues = (seminary: SeminaryDetail): SeminaryFormValues => ({
  name: seminary.name,
  seminaryType: String(seminary.seminaryType),
  stageIds: seminary.stageIds.map(String),
  locatedInDioceseId: idToText(seminary.locatedInDioceseId),
  addressLine1: seminary.addressLine1 ?? '',
  addressLine2: seminary.addressLine2 ?? '',
  city: seminary.city,
  county: seminary.county ?? '',
  stateId: idToText(seminary.stateId),
  zipCode: seminary.zipCode ?? '',
  countryId: idToText(seminary.countryId),
  phone: seminary.phone ?? '',
  fax: seminary.fax ?? '',
  email: seminary.email,
  website: seminary.website ?? '',
  adminFirstName: seminary.adminFirstName ?? '',
  adminLastName: seminary.adminLastName ?? '',
  adminEmail: seminary.adminEmail ?? '',
  adminMobile: seminary.adminMobile ?? '',
  adminPassword: '',
  confirmPassword: '',
})

/** The body of an update call (the seminary fields only). */
export const toInput = (values: SeminaryFormValues): SeminaryInput => ({
  name: values.name.trim(),
  abbreviation: null,
  seminaryType: toPositiveInt(values.seminaryType) ?? 0,
  stageIds: values.stageIds.map((stage) => toPositiveInt(stage) ?? 0),
  locatedInDioceseId: toPositiveInt(values.locatedInDioceseId) ?? 0,
  establishedOn: null,
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: values.city.trim(),
  county: emptyToUndefined(values.county) ?? null,
  stateId: toPositiveInt(values.stateId) ?? null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  countryId: toPositiveInt(values.countryId) ?? 0,
  phone: emptyToUndefined(values.phone) ?? null,
  fax: emptyToUndefined(values.fax) ?? null,
  email: values.email.trim(),
  website: emptyToUndefined(values.website) ?? null,
})

/** The body of an add call: the seminary fields and the first Administrator (the confirmation is not sent). */
export const toCreateInput = (values: SeminaryFormValues): SeminaryCreateInput => ({
  ...toInput(values),
  adminFirstName: values.adminFirstName.trim(),
  adminLastName: values.adminLastName.trim(),
  adminEmail: values.adminEmail.trim(),
  adminMobile: emptyToUndefined(values.adminMobile) ?? null,
  adminPassword: values.adminPassword,
})
