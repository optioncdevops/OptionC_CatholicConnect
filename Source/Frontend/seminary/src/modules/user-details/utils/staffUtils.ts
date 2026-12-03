import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { todayIsoDate, toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { StaffAddInput, StaffBaseInput, StaffDetail, StaffFormValues, StaffQuery, StaffUpdateInput } from '../types/Staff.types'

const ROLE = { admin: 'Admin', formator: 'Formator', faculty: 'Faculty' } as const
const GROUP = { administration: 'Administration', formationDecisions: 'Formation Decisions' } as const

export const ROLE_OPTIONS: FieldOption[] = [
  { value: ROLE.admin, label: ROLE.admin, description: 'Runs the seminary in the portal.' },
  { value: ROLE.formator, label: ROLE.formator, description: 'Own assigned seminarians; writes evaluation drafts, proposes stages, votes.' },
  { value: ROLE.faculty, label: ROLE.faculty, description: 'Enters grades for own courses; comments and votes.' },
]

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

/** The roles of a staff member as one label ("Admin, Formator"); empty when no role is given yet. */
export const roleLabel = (staff: { isAdmin: boolean; isFormator: boolean; isFaculty: boolean }): string =>
  [staff.isAdmin ? ROLE.admin : '', staff.isFormator ? ROLE.formator : '', staff.isFaculty ? ROLE.faculty : ''].filter((role) => role !== '').join(', ')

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

export const toStaffFormValues = (staff: StaffDetail | undefined): StaffFormValues => ({
  firstName: staff?.firstName ?? '', lastName: staff?.lastName ?? '', email: staff?.email ?? '', password: '', phone: staff?.mobile ?? '',
  roles: staff ? roleLabel(staff).split(', ').filter((role) => role !== '') : [], groups: staff ? groupLabels(staff) : [], confidential: staff?.hasConfidentialDocuments ?? false,
  startDate: staff ? toInputDate(staff.startDate) : todayIsoDate(), endDate: toInputDate(staff?.endDate),
})

const toStaffBaseInput = (values: StaffFormValues): StaffBaseInput => {
  const admin = values.roles.includes(ROLE.admin)
  return {
    firstName: values.firstName.trim(), lastName: values.lastName.trim(), mobile: values.phone.trim() || null, isAdmin: admin, isFormator: values.roles.includes(ROLE.formator),
    isFaculty: values.roles.includes(ROLE.faculty), hasAdministration: admin && values.groups.includes(GROUP.administration), hasFormationDecisions: admin && values.groups.includes(GROUP.formationDecisions),
    hasConfidentialDocuments: values.confidential, startDate: values.startDate, endDate: values.endDate === '' ? null : values.endDate,
  }
}

export const toStaffAddInput = (values: StaffFormValues): StaffAddInput => ({ ...toStaffBaseInput(values), email: values.email.trim(), password: values.password === '' ? null : values.password })

export const toStaffUpdateInput = (id: number, values: StaffFormValues): StaffUpdateInput => ({ ...toStaffBaseInput(values), id })
