import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { todayIsoDate, toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, splitList, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import { STAFF_UNITED_STATES_COUNTRY_ID } from '../validators/Staff.validator'
import type { StaffAddInput, StaffBaseInput, StaffDetail, StaffFormValues, StaffOption, StaffQuery, StaffRoleOption, StaffStateOption, StaffUpdateInput } from '../types/Staff.types'

/** The role number of Admin; the roles are defined in the stored procedure Seminary.usp_Staff_Manage (1 Admin, 2 Formator, 3 Faculty) and read from Staff/GetStaffOptions. */
export const STAFF_ROLE_ADMIN = 1

/** The routes of the staff pages: the list is the Staff tab of User Details; add and edit are pages (the edit identity travels in location.state, rule F-22). */
export const STAFF_PATHS = { list: '/user-details', add: '/add-staff', edit: '/edit-staff' } as const

const GROUP = { administration: 'Administration', formationDecisions: 'Formation Decisions' } as const

export const GROUP_OPTIONS: FieldOption[] = [
  { value: GROUP.administration, label: GROUP.administration, description: 'Profile, staff rights, settings, semesters, internships, reports, audit log.' },
  { value: GROUP.formationDecisions, label: GROUP.formationDecisions, description: 'Accept applications, approve stages, sign and release evaluations, milestones.' },
]

/** The staff status of the list (computed by the API): 1 Active, 2 Ended, 3 Future. */
export const STAFF_STATUS = Object.freeze({ active: 1, ended: 2, future: 3 } as const)
export const STAFF_STATUS_LABEL: Record<number, string> = { 1: 'Active', 2: 'Ended', 3: 'Future' }
export const STAFF_STATUS_TONE: Record<number, BadgeTone> = { 1: 'success', 2: 'neutral', 3: 'info' }

/** The sort columns of `Staff/GetStaffList` by table column id. */
const SORT_COLUMNS: Record<string, string> = { name: 'Name', startDate: 'StartDate', status: 'Status' }

/** The role numbers of a staff member ("1,3" from the API); empty when no role is given yet. */
export const roleNumbers = (staff: { roleIds: string }): number[] => splitList(staff.roleIds).map(toPositiveInt).filter((role): role is number => role !== undefined)

/** Whether the chosen role (the select value) is Admin, the only role that carries permission groups. */
export const isAdminRole = (roleId: string): boolean => toPositiveInt(roleId) === STAFF_ROLE_ADMIN

/** The options of the Role dropdown: the role number is the value, the role name the label (both from the stored procedure). */
export const roleOptions = (roles: StaffRoleOption[] | undefined): FieldOption[] => (roles ?? []).map((role) => ({ value: idToText(role.id), label: role.name }))

/** The permission groups of a staff member. */
export const groupLabels = (staff: { hasAdministration: boolean; hasFormationDecisions: boolean }): string[] =>
  [staff.hasAdministration ? GROUP.administration : '', staff.hasFormationDecisions ? GROUP.formationDecisions : ''].filter((group) => group !== '')

export const toStaffQuery = (state: TableState): StaffQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: SORT_COLUMNS[state.sorting[0]?.id ?? ''],
  sortDescending: state.sorting[0]?.desc,
})

/** The gender choices of the form (`Gender`: 0 Male, 1 Female). */
export const STAFF_GENDER_OPTIONS: FieldOption[] = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** The options of a list of dbo rows (the prefixes, the countries): the id is the value, the name the label. */
export const staffOptionList = (rows: StaffOption[] | undefined): FieldOption[] => (rows ?? []).map((row) => ({ value: idToText(row.id), label: row.name }))

/** Whether the chosen country (the select value) is the United States, whose zip code is shaped as 5 digits or ZIP+4 while it is typed. */
export const isUnitedStates = (countryId: string): boolean => toPositiveInt(countryId) === STAFF_UNITED_STATES_COUNTRY_ID

/** The states of one country, or none while no country is chosen. */
export const statesOfCountry = (states: StaffStateOption[] | undefined, countryId: string): FieldOption[] =>
  (states ?? []).filter((state) => idToText(state.countryId) === countryId).map((state) => ({ value: idToText(state.id), label: state.name }))

/** Whether a state value no longer belongs to the chosen country (so it is cleared). */
export const stateIsStale = (states: StaffStateOption[] | undefined, stateId: string, countryId: string): boolean =>
  states !== undefined && stateId !== '' && !states.some((state) => idToText(state.id) === stateId && idToText(state.countryId) === countryId)

export const toStaffFormValues = (staff: StaffDetail | undefined): StaffFormValues => ({
  prefixId: idToText(staff?.prefixId), firstName: staff?.firstName ?? '', middleName: staff?.middleName ?? '', lastName: staff?.lastName ?? '',
  gender: staff?.gender === null || staff?.gender === undefined ? '' : String(staff.gender), dateOfBirth: toInputDate(staff?.dateOfBirth), phone: staff?.mobile ?? '',
  contactEmail: staff?.contactEmail ?? '', addressLine1: staff?.addressLine1 ?? '', addressLine2: staff?.addressLine2 ?? '', city: staff?.city ?? '',
  countryId: staff ? idToText(staff.countryId) : idToText(STAFF_UNITED_STATES_COUNTRY_ID), stateId: idToText(staff?.stateId), zipCode: staff?.zipCode ?? '',
  mailingSameAsAddress: staff?.mailingSameAsAddress ?? true, mailingAddressLine1: staff?.mailingAddressLine1 ?? '', mailingAddressLine2: staff?.mailingAddressLine2 ?? '',
  mailingCity: staff?.mailingCity ?? '', mailingCountryId: staff ? idToText(staff.mailingCountryId) : idToText(STAFF_UNITED_STATES_COUNTRY_ID), mailingStateId: idToText(staff?.mailingStateId), mailingZipCode: staff?.mailingZipCode ?? '',
  email: staff?.email ?? '', password: '', confirmPassword: '', roleId: staff ? idToText(roleNumbers(staff)[0]) : '', groups: staff ? groupLabels(staff) : [],
  isActive: staff?.accountIsActive ?? true,
  startDate: staff ? toInputDate(staff.startDate) : todayIsoDate(), endDate: toInputDate(staff?.endDate),
})

/** The role numbers to save: the one the person chose; a person who holds several keeps them while the first is left as it is (the form shows one). */
const chosenRoles = (values: StaffFormValues, staff: StaffDetail | undefined): number[] => {
  const chosen = toPositiveInt(values.roleId)
  const kept = staff ? roleNumbers(staff) : []
  if (kept.length > 1 && kept[0] === chosen) return kept
  return chosen === undefined ? [] : [chosen]
}

const toStaffBaseInput = (values: StaffFormValues, staff: StaffDetail | undefined): StaffBaseInput => {
  const roleIds = chosenRoles(values, staff)
  const admin = roleIds.includes(STAFF_ROLE_ADMIN)
  const separate = !values.mailingSameAsAddress
  return {
    email: values.email.trim(), firstName: values.firstName.trim(), lastName: values.lastName.trim(), mobile: values.phone.trim() || null, roleIds,
    prefixId: toPositiveInt(values.prefixId) ?? null, middleName: emptyToUndefined(values.middleName.trim()) ?? null, gender: toNumberOrUndefined(values.gender) ?? null,
    dateOfBirth: values.dateOfBirth === '' ? null : values.dateOfBirth, contactEmail: emptyToUndefined(values.contactEmail.trim()) ?? null,
    addressLine1: emptyToUndefined(values.addressLine1.trim()) ?? null, addressLine2: emptyToUndefined(values.addressLine2.trim()) ?? null, city: emptyToUndefined(values.city.trim()) ?? null,
    stateId: toPositiveInt(values.stateId) ?? null, zipCode: emptyToUndefined(values.zipCode.trim()) ?? null, countryId: toPositiveInt(values.countryId) ?? null,
    mailingSameAsAddress: values.mailingSameAsAddress,
    mailingAddressLine1: separate ? emptyToUndefined(values.mailingAddressLine1.trim()) ?? null : null, mailingAddressLine2: separate ? emptyToUndefined(values.mailingAddressLine2.trim()) ?? null : null,
    mailingCity: separate ? emptyToUndefined(values.mailingCity.trim()) ?? null : null, mailingStateId: separate ? toPositiveInt(values.mailingStateId) ?? null : null,
    mailingZipCode: separate ? emptyToUndefined(values.mailingZipCode.trim()) ?? null : null, mailingCountryId: separate ? toPositiveInt(values.mailingCountryId) ?? null : null,
    notes: staff?.notes ?? null, isActive: values.isActive, isLocked: staff?.isLocked ?? false,
    hasAdministration: admin && values.groups.includes(GROUP.administration), hasFormationDecisions: admin && values.groups.includes(GROUP.formationDecisions),
    hasConfidentialDocuments: staff?.hasConfidentialDocuments ?? false, startDate: values.startDate, endDate: values.endDate === '' ? null : values.endDate,
  }
}

export const toStaffAddInput = (values: StaffFormValues): StaffAddInput => ({ ...toStaffBaseInput(values, undefined), password: values.password === '' ? null : values.password })

export const toStaffUpdateInput = (id: number, values: StaffFormValues, staff: StaffDetail | undefined): StaffUpdateInput => ({ ...toStaffBaseInput(values, staff), id })