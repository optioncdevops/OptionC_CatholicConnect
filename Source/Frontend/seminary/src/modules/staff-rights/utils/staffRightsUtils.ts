import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { RIGHT_MENUS, TODAY } from '@prototype'
import type { DirectoryPerson, MenuKey, PermissionGroup, StaffFormValues, StaffInput, StaffRole, StaffRow, StaffStatus, UserRightRow } from '../types/StaffRights.types'

export const ROLE_OPTIONS: FieldOption[] = [
  { value: 'Admin', label: 'Admin', description: 'Runs the seminary in the portal; needs a permission group.' },
  { value: 'Formator', label: 'Formator', description: 'Own assigned seminarians; writes evaluation drafts, proposes stages, votes.' },
  { value: 'Faculty', label: 'Faculty', description: 'Enters grades for own courses; comments and votes.' },
]

export const GROUP_OPTIONS: FieldOption[] = [
  { value: 'Administration', label: 'Administration', description: 'Profile, staff and rights, settings, semesters, internships, reports, audit log.' },
  { value: 'Formation Decisions', label: 'Formation Decisions', description: 'Accept applications, approve stages, sign and release evaluations, milestones.' },
]

export const TITLE_OPTIONS: FieldOption[] = ['Fr.', 'Rev.', 'Br.', 'Sr.', 'Deacon', 'Dr.', 'Mr.', 'Mrs.', 'Ms.'].map((title) => ({ value: title, label: title }))

export const STATUS_OPTIONS: FieldOption[] = ['Active', 'Ended', 'Future'].map((status) => ({ value: status, label: status }))

export const ROLE_FILTER_OPTIONS: FieldOption[] = [...ROLE_OPTIONS.map(({ value, label }) => ({ value, label })), { value: 'none', label: 'No Role Yet' }]

export const STATUS_TONE: Record<StaffStatus, BadgeTone> = { Active: 'success', Ended: 'neutral', Future: 'info' }

/** The column titles of the User Rights matrix, in the order of the sidebar. */
export const MENU_LABELS: Record<MenuKey, string> = {
  dashboard: 'Dashboard', admissions: 'Admissions', seminarians: 'Seminarians', formation: 'Formation', evaluations: 'Evaluations', academics: 'Academics',
  internships: 'Internships', milestones: 'Milestones', reports: 'Reports', administration: 'Administration',
}

export const RIGHT_COLUMNS: readonly MenuKey[] = RIGHT_MENUS

export const EMPTY_STAFF_VALUES: StaffFormValues = { directoryId: '', title: '', firstName: '', lastName: '', email: '', phone: '', roles: [], groups: [], confidential: false, startDate: TODAY, endDate: '' }

export const toStaffFormValues = (staff: StaffRow | null): StaffFormValues => (staff ? {
  directoryId: '', title: staff.title, firstName: staff.firstName, lastName: staff.lastName, email: staff.email, phone: staff.phone, roles: staff.roles, groups: staff.groups,
  confidential: staff.confidential, startDate: staff.startDate, endDate: staff.endDate ?? '',
} : EMPTY_STAFF_VALUES)

export const toStaffInput = (values: StaffFormValues): StaffInput => ({
  directoryId: toPositiveInt(values.directoryId) ?? null, title: values.title, firstName: values.firstName.trim(), lastName: values.lastName.trim(),
  email: values.email.trim(), phone: values.phone.trim(), roles: values.roles as StaffRole[], groups: values.roles.includes('Admin') ? values.groups as PermissionGroup[] : [],
  confidential: values.confidential, startDate: values.startDate, endDate: values.endDate === '' ? null : values.endDate,
})

export const directoryOptions = (people: readonly DirectoryPerson[]): FieldOption[] =>
  people.map((person) => ({ value: String(person.id), label: `${person.title} ${person.firstName} ${person.lastName}`, description: person.email }))

/** The staff list after the Role and Status filters. */
export const filterStaff = (rows: readonly StaffRow[], role: string | null, status: string | null): StaffRow[] =>
  rows.filter((row) => (!role || (role === 'none' ? row.roles.length === 0 : row.roles.includes(role as StaffRole))) && (!status || row.status === status))

/** A row of the matrix with one menu ticked or cleared. */
export const toggleRight = (row: UserRightRow, key: MenuKey, on: boolean): UserRightRow =>
  ({ ...row, rights: on ? RIGHT_COLUMNS.filter((item) => item === key || row.rights.includes(item)) : row.rights.filter((item) => item !== key) })

/** True when every menu of the row is ticked. */
export const hasAllRights = (row: UserRightRow): boolean => RIGHT_COLUMNS.every((key) => row.rights.includes(key))
