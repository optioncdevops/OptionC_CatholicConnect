import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import { isoDatePart } from '@app/utilities/dateFormat'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  StaffDetail, StaffFormValues, StaffGender, StaffImportResult, StaffInput, StaffLookup, StaffMissionParishOption, StaffParishOption, StaffQuery, StaffStateOption, StaffSummary,
} from '../types/Staff.types'

/** The routes of the staff screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const STAFF_PATHS = Object.freeze({
  list: '/staff',
  add: '/add-staff',
  edit: '/edit-staff',
  import: '/import-staff',
} as const)

/** The gender choices of the form (`Gender`: 0 Male, 1 Female). */
export const STAFF_GENDER_OPTIONS = Object.freeze([{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }] as const)

/** The id a staff screen received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const staffIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query from the table state: the page, the sort and the search. */
export const toStaffQuery = (state: TableState): StaffQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** Whether a directory row opens the staff form (view, edit, delete): only an account with a staff record that is not the administrator. A preview: the API refuses the others. */
export const isStaffEditable = (staff: StaffSummary): boolean => staff.hasStaffRecord && !staff.isAdministrator

/** A form list of the API as select options (the id as text). */
export const toSelectOptions = (list: readonly StaffLookup[]) => list.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The roles the person holds, as select options for the primary role (it must be one of the selected roles). */
export const toPrimaryRoleOptions = (roles: readonly StaffLookup[], selectedIds: readonly string[]) => toSelectOptions(roles.filter((role) => selectedIds.includes(idToText(role.id))))

/** The parishes as select options: "Name, City". */
export const toParishOptions = (parishes: readonly StaffParishOption[]) => parishes.map((parish) => ({ value: idToText(parish.id), label: `${parish.name}, ${parish.city}` }))

/** The mission parishes of the chosen parish as select options (all of them while no parish is chosen). */
export const toMissionParishOptions = (missionParishes: readonly StaffMissionParishOption[], parishId: string) =>
  toParishOptions(missionParishes.filter((missionParish) => parishId === '' || idToText(missionParish.parishId) === parishId))

/** The states of the chosen country as select options (a state belongs to one country; the API refuses the pair otherwise). */
export const toStateOptions = (states: readonly StaffStateOption[], countryId: string) =>
  toSelectOptions(states.filter((state) => idToText(state.countryId) === countryId))

/** A gender choice (`'0'`, `'1'`) as the API value, or `null` when none is chosen. */
const toGender = (value: string): StaffGender | null => (value === '0' ? 0 : value === '1' ? 1 : null)

/** A new form: the mailing address is the physical address and the account starts active and unlocked. */
export const emptyStaff = (): StaffFormValues => ({
  code: '', prefixId: '', firstName: '', middleName: '', lastName: '', gender: '', birthDate: '', bloodGroupId: '', parishId: '', missionParishId: '', roleIds: [], primaryRoleId: '',
  mobile: '', contactEmail: '', addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '', mailingSameAsAddress: true, mailingAddressLine1: '',
  mailingAddressLine2: '', mailingCity: '', mailingCountryId: '', mailingStateId: '', mailingZipCode: '', loginEmail: '', password: '', confirmPassword: '',
  isLocked: false, isActive: true, notes: '',
})

/** The edit form of an existing staff member; the password fields start empty (the API never sends a password). */
export const toFormValues = ({ staff, roleIds }: StaffDetail): StaffFormValues => ({
  ...emptyStaff(),
  code: staff.code,
  prefixId: idToText(staff.prefixId),
  firstName: staff.firstName,
  middleName: staff.middleName ?? '',
  lastName: staff.lastName ?? '',
  gender: staff.gender === null ? '' : String(staff.gender),
  birthDate: isoDatePart(staff.birthDate),
  bloodGroupId: idToText(staff.bloodGroupId),
  parishId: idToText(staff.parishId),
  missionParishId: idToText(staff.missionParishId),
  roleIds: roleIds.map((roleId) => idToText(roleId)),
  primaryRoleId: idToText(staff.primaryRoleId),
  mobile: formatUsPhone(staff.mobile),
  contactEmail: staff.contactEmail ?? '',
  addressLine1: staff.addressLine1 ?? '',
  addressLine2: staff.addressLine2 ?? '',
  city: staff.city ?? '',
  countryId: idToText(staff.countryId),
  stateId: idToText(staff.stateId),
  zipCode: formatUsZip(staff.zipCode),
  mailingSameAsAddress: staff.mailingSameAsAddress,
  mailingAddressLine1: staff.mailingAddressLine1 ?? '',
  mailingAddressLine2: staff.mailingAddressLine2 ?? '',
  mailingCity: staff.mailingCity ?? '',
  mailingCountryId: idToText(staff.mailingCountryId),
  mailingStateId: idToText(staff.mailingStateId),
  mailingZipCode: formatUsZip(staff.mailingZipCode),
  loginEmail: staff.email,
  isLocked: staff.isLocked,
  isActive: staff.isActive,
  notes: staff.notes ?? '',
})

/** The body of an add or update call: the code only on an add, the password only when typed. */
export const toInput = (v: StaffFormValues, isNew: boolean): StaffInput => ({
  ...(isNew ? { code: emptyToUndefined(v.code) ?? null } : {}),
  firstName: v.firstName.trim(),
  lastName: v.lastName.trim(),
  gender: toGender(v.gender),
  prefixId: toPositiveInt(v.prefixId) ?? null,
  middleName: emptyToUndefined(v.middleName) ?? null,
  birthDate: emptyToUndefined(v.birthDate) ?? null,
  bloodGroupId: toPositiveInt(v.bloodGroupId) ?? null,
  parishId: toPositiveInt(v.parishId) ?? null,
  missionParishId: toPositiveInt(v.missionParishId) ?? null,
  contactEmail: emptyToUndefined(v.contactEmail) ?? null,
  mobile: v.mobile.trim(),
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId) ?? null,
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? null,
  mailingSameAsAddress: v.mailingSameAsAddress,
  mailingAddressLine1: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingAddressLine1) ?? null,
  mailingAddressLine2: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingAddressLine2) ?? null,
  mailingCity: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingCity) ?? null,
  mailingStateId: v.mailingSameAsAddress ? null : toPositiveInt(v.mailingStateId) ?? null,
  mailingZipCode: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingZipCode) ?? null,
  mailingCountryId: v.mailingSameAsAddress ? null : toPositiveInt(v.mailingCountryId) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
  loginEmail: v.loginEmail.trim(),
  password: emptyToUndefined(v.password) ?? null,
  confirmPassword: emptyToUndefined(v.confirmPassword) ?? null,
  isLocked: v.isLocked,
  isActive: v.isActive,
  primaryRoleId: toPositiveInt(v.primaryRoleId) ?? 0,
  roleIds: v.roleIds.map((roleId) => toPositiveInt(roleId) ?? 0),
})

/** The steps of the import page, in order (the legacy wording). */
export const STAFF_IMPORT_STEPS = Object.freeze(['Download Template', 'Upload Data', 'Validate Data', 'Save Data'] as const)

/** The name the downloaded import template is saved under. */
export const STAFF_IMPORT_TEMPLATE_FILE_NAME = 'StaffTemplate.xlsx'

/** The validation result a refused import answer carries (a 422 holds the same shape as the validation in its `resultData`), or `undefined` when the failure holds none. */
export const staffImportResultFromError = (error: unknown): StaffImportResult | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const { resultData } = error.body
  if (typeof resultData !== 'object' || resultData === null || !('rows' in resultData) || !('errors' in resultData)) return undefined
  return Array.isArray(resultData.rows) && Array.isArray(resultData.errors) ? (resultData as StaffImportResult) : undefined
}
