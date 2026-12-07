import type { TableState } from '@app/components/dataTable'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, flagToBoolean, idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Seminary, SeminaryCountryOption, SeminaryCreateInput, SeminaryFormValues, SeminaryInput, SeminaryListQuery, SeminaryOption, SeminaryOwnerFormValues, SeminaryOwnerInput, SeminaryProvinceOption,
  SeminaryStateOption, SeminaryTransferFormValues, SeminaryTransferInput,
} from '../types/Seminary.types'
import { SEMINARY_OWNER_CONGREGATION, SEMINARY_OWNER_DIOCESE, SEMINARY_STAGE_MINOR_PATHWAY, SEMINARY_TYPE_MINOR, isReligiousOwnedByDiocese, type SeminaryCurrentOwner } from '../validators/Seminary.validator'

/** The routes of the seminary screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const SEMINARY_PATHS = Object.freeze({
  list: '/seminaries',
  add: '/add-seminary',
  edit: '/edit-seminary',
} as const)

/** The owner types (the API's values). */
export const SEMINARY_OWNER_TYPE_OPTIONS = Object.freeze([
  { value: SEMINARY_OWNER_DIOCESE, label: 'Diocese' },
  { value: SEMINARY_OWNER_CONGREGATION, label: 'Congregation' },
] as const)

/** The Status filter of the list (the value is the API's `isActive` as text). */
export const SEMINARY_STATUS_OPTIONS = Object.freeze([{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }] as const)

/** The seminary types (only these three), the value is the API code as text. */
export const SEMINARY_TYPE_OPTIONS = Object.freeze([
  { value: '1', label: 'Minor Seminary' },
  { value: '2', label: 'Major Seminary' },
  { value: '3', label: 'Religious Seminary' },
] as const)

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

/** The type choices of the owner type: a Diocese owns only a Minor or a Major Seminary, a Congregation any of the three. */
export const seminaryTypeOptionsFor = (ownerType: string) => SEMINARY_TYPE_OPTIONS.filter((option) => !isReligiousOwnedByDiocese(option.value, ownerType))

/** The label of an option value, or `''` when the value is unknown. */
const labelOf = (options: readonly { value: string; label: string }[], value: number | null | undefined): string => options.find((option) => option.value === intToText(value))?.label ?? ''

/** The text of the Type column for the API code. */
export const seminaryTypeLabel = (seminaryType: number): string => labelOf(SEMINARY_TYPE_OPTIONS, seminaryType)

/** The text of the Owner Type column for the API code. */
export const seminaryOwnerTypeLabel = (ownerType: number): string => labelOf(SEMINARY_OWNER_TYPE_OPTIONS, ownerType)

/** The text of the Status column. */
export const seminaryStatusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** The id an edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const seminaryIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query from the table state and the filters: the page, the sort (a column key the API whitelists), the search, the owner type and the status. */
export const toSeminaryListQuery = (state: TableState, ownerType: string | null, status: string | null): SeminaryListQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  ownerType: toPositiveInt(ownerType),
  isActive: status === null || status === '' ? undefined : flagToBoolean(status),
})

/** The choices of a select built from an API list. */
export const toSelectOptions = (items: readonly SeminaryOption[] | undefined) => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The label of one country, "Name (Code)" (for example "United States (US)"), or the name alone when the country has no code; the select's search matches both. */
export const countryOptionLabel = (country: SeminaryCountryOption) => (country.code?.trim() ? `${country.name} (${country.code.trim()})` : country.name)

/** The Country select options, labelled by `countryOptionLabel`. */
export const toCountryOptions = (countries: readonly SeminaryCountryOption[] | undefined) => (countries ?? []).map((country) => ({ value: idToText(country.id), label: countryOptionLabel(country) }))

/** The states of the chosen country (all states while no country is chosen). */
export const statesOfCountry = (states: readonly SeminaryStateOption[] | undefined, countryId: string) =>
  toSelectOptions((states ?? []).filter((state) => countryId === '' || idToText(state.countryId) === countryId))

/** The provinces of the chosen congregation (none while no congregation is chosen). */
export const provincesOfCongregation = (provinces: readonly SeminaryProvinceOption[] | undefined, congregationId: string) =>
  toSelectOptions((provinces ?? []).filter((province) => congregationId !== '' && idToText(province.congregationId) === congregationId))

/** True when the chosen province is not one of the chosen congregation (it is then cleared). */
export const isStaleProvince = (provinces: readonly SeminaryProvinceOption[] | undefined, congregationId: string, provinceId: string): boolean =>
  provinceId !== '' && !(provinces ?? []).some((province) => idToText(province.id) === provinceId && idToText(province.congregationId) === congregationId)

/** A new form: a diocesan seminary, nothing else chosen. */
export const emptySeminary = (): SeminaryFormValues => ({
  ownerType: SEMINARY_OWNER_DIOCESE, ownerDioceseId: '', ownerCongregationId: '', ownerProvinceId: '',
  name: '', seminaryType: '', stageIds: [], locatedInDioceseId: '', addressLine1: '', addressLine2: '', city: '',
  county: '', stateId: '', zipCode: '', countryId: '', phone: '', fax: '', email: '', website: '', adminFirstName: '', adminLastName: '', adminEmail: '', adminMobile: '', adminPassword: '',
  confirmPassword: '',
})

/** The current owner of a seminary as owner form values. */
export const toOwnerFormValues = (seminary: Seminary): SeminaryOwnerFormValues => ({
  ownerType: intToText(seminary.ownerType),
  ownerDioceseId: idToText(seminary.ownerDioceseId),
  ownerCongregationId: idToText(seminary.ownerCongregationId),
  ownerProvinceId: idToText(seminary.ownerProvinceId),
})

/** The current owner and type, for the same-owner and the Religious Seminary owner rules of the transfer dialog. */
export const toCurrentOwner = (seminary: Seminary): SeminaryCurrentOwner => ({ ...toOwnerFormValues(seminary), seminaryType: intToText(seminary.seminaryType) })

/** Fills the edit form from the API record: the ids become the text of the selects, the owner and the Administrator are shown read only. */
export const toFormValues = (seminary: Seminary): SeminaryFormValues => ({
  ...toOwnerFormValues(seminary),
  name: seminary.name,
  seminaryType: intToText(seminary.seminaryType),
  stageIds: seminary.stageIds.map(idToText),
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

/** The owner as the API takes it: the diocese for a diocesan seminary, the congregation and its optional province otherwise. */
const toOwnerInput = (values: SeminaryOwnerFormValues): SeminaryOwnerInput => {
  const isDiocese = values.ownerType === SEMINARY_OWNER_DIOCESE
  return {
    ownerType: toPositiveInt(values.ownerType) ?? 0,
    ownerDioceseId: isDiocese ? toPositiveInt(values.ownerDioceseId) ?? null : null,
    ownerCongregationId: isDiocese ? null : toPositiveInt(values.ownerCongregationId) ?? null,
    ownerProvinceId: isDiocese ? null : toPositiveInt(values.ownerProvinceId) ?? null,
  }
}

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

/** The body of an add call: the owner, the seminary fields and the first Administrator (the confirmation is not sent). */
export const toCreateInput = (values: SeminaryFormValues): SeminaryCreateInput => ({
  ...toOwnerInput(values),
  ...toInput(values),
  adminFirstName: values.adminFirstName.trim(),
  adminLastName: values.adminLastName.trim(),
  adminEmail: values.adminEmail.trim(),
  adminMobile: emptyToUndefined(values.adminMobile) ?? null,
  adminPassword: values.adminPassword,
})

/** The new owner types a seminary of this type may move to: a Religious Seminary only to a Congregation. */
export const transferOwnerTypeOptionsFor = (seminaryType: number) =>
  SEMINARY_OWNER_TYPE_OPTIONS.filter((option) => !isReligiousOwnedByDiocese(intToText(seminaryType), option.value))

/** A new transfer, effective today: a diocese as the new owner, a congregation for a Religious Seminary. */
export const emptyTransfer = (seminaryType: number): SeminaryTransferFormValues => ({
  ownerType: transferOwnerTypeOptionsFor(seminaryType)[0]?.value ?? SEMINARY_OWNER_CONGREGATION, ownerDioceseId: '', ownerCongregationId: '', ownerProvinceId: '', reason: '', effectiveDate: todayIsoDate(),
})

/** The body of a transfer call. */
export const toTransferInput = (id: number, values: SeminaryTransferFormValues): SeminaryTransferInput => ({
  id,
  ...toOwnerInput(values),
  reason: values.reason.trim(),
  effectiveDate: values.effectiveDate,
})
