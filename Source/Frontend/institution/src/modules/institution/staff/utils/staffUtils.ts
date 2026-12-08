import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { ApiError } from '@app/config/httpClient'
import { toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { StaffFieldsInput, StaffFormValues, StaffImportResult, StaffInput, StaffJobRoleOption, StaffQuery, StaffRecord, StaffRecordState, StaffSource, StaffUpdateInput } from '../types/Staff.types'
import { ENTERED_PERSON_SOURCE } from '../validators/Staff.validator'

/** The routes of the Staff module (rule F-22). */
export const STAFF_PATHS = Object.freeze({ list: '/staff', add: '/add-staff', edit: '/edit-staff', details: '/staff-details', import: '/import-staff' } as const)

/** The Status filter: current (default) or past rows; cleared = all. */
export const STAFF_STATUS_OPTIONS = [
  { value: '1', label: 'Current' },
  { value: '2', label: 'Past' },
]

/** The default Status filter. */
export const DEFAULT_STAFF_STATUS = '1'

/** The Source filter (`StaffSource` of the API). */
export const STAFF_SOURCE_OPTIONS = [
  { value: '1', label: 'Entered By The Institution' },
  { value: '2', label: 'Assigned By Congregation' },
  { value: '3', label: 'Parish Member' },
  { value: '4', label: 'Pastor' },
  { value: '5', label: 'Religious' },
]

/** Who the person of Add Staff is: entered here, or picked from the diocese. */
export const PERSON_SOURCE_OPTIONS = [
  { value: ENTERED_PERSON_SOURCE, label: 'Entered By The Institution' },
  { value: '3', label: 'Parish Member' },
  { value: '4', label: 'Pastor' },
  { value: '5', label: 'Religious' },
]

/** The access choices of the Access tab (`StaffAccessLevel` of the API). */
export const ACCESS_LEVEL_OPTIONS = [
  { value: '0', label: 'None' },
  { value: '1', label: 'View' },
  { value: '2', label: 'Manage' },
]

/** The portal role of an Institution Admin (`InstitutionPortalRole.Admin`). */
export const ADMIN_PORTAL_ROLE = 1

/** The steps of Import Staff. */
export const STAFF_IMPORT_STEPS = Object.freeze(['Download Template', 'Upload Workbook', 'Check The Rows', 'Confirm Or Discard'] as const)

/** The name the downloaded template is saved under. */
export const STAFF_IMPORT_TEMPLATE_FILE_NAME = 'StaffTemplate.xlsx'

/** The badge tone of a source: a congregation row stands out (read only). */
export const sourceTone = (source: StaffSource): BadgeTone => (source === 2 ? 'info' : source === 1 ? 'neutral' : 'success')

/** The list query from the table state and the filters. */
export const toStaffQuery = (state: TableState, status: string | null, jobRoleId: string | null, source: string | null): StaffQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: toPositiveInt(status),
  jobRoleId: toPositiveInt(jobRoleId),
  source: toPositiveInt(source),
})

/** The options of a Job Role select. */
export const toJobRoleOptions = (roles: readonly StaffJobRoleOption[]) => roles.map((role) => ({ value: idToText(role.id), label: role.name, description: role.categoryName }))

/** An empty Add Staff form. */
export const emptyStaff = (): StaffFormValues => ({
  personSource: ENTERED_PERSON_SOURCE, personId: '', firstName: '', lastName: '', email: '', phone: '', addressLine1: '', addressLine2: '', city: '', zipCode: '', jobRoleId: '', dateFrom: '', notes: '',
})

/** The form values of a stored row. */
export const toStaffFormValues = (row: StaffRecord): StaffFormValues => ({
  personSource: String(row.personSource),
  personId: idToText(row.personId),
  firstName: row.firstName,
  lastName: row.lastName,
  email: row.email ?? '',
  phone: row.phone ?? '',
  addressLine1: row.addressLine1 ?? '',
  addressLine2: row.addressLine2 ?? '',
  city: row.city ?? '',
  zipCode: row.zipCode ?? '',
  jobRoleId: idToText(row.jobRoleId),
  dateFrom: toInputDate(row.dateFrom),
  notes: row.notes ?? '',
})

/** The shared fields of a save; the person's own fields only for an entered person. */
const toFields = (v: StaffFormValues, entered: boolean, stored?: StaffRecord): StaffFieldsInput => ({
  jobRoleId: toPositiveInt(v.jobRoleId) ?? 0,
  dateFrom: v.dateFrom,
  notes: emptyToUndefined(v.notes) ?? null,
  firstName: entered || stored ? v.firstName.trim() : null,
  lastName: entered || stored ? v.lastName.trim() : null,
  email: entered ? emptyToUndefined(v.email) ?? null : null,
  phone: entered ? emptyToUndefined(v.phone) ?? null : null,
  addressLine1: entered ? emptyToUndefined(v.addressLine1) ?? null : null,
  addressLine2: entered ? emptyToUndefined(v.addressLine2) ?? null : null,
  city: entered ? emptyToUndefined(v.city) ?? null : null,
  stateId: stored?.stateId ?? null,
  zipCode: entered ? emptyToUndefined(v.zipCode) ?? null : null,
  countryId: stored?.countryId ?? null,
})

/** The body of Add Staff. */
export const toStaffInput = (v: StaffFormValues): StaffInput => {
  const entered = v.personSource === ENTERED_PERSON_SOURCE
  return { ...toFields(v, entered), personSource: toPositiveInt(v.personSource) ?? 0, personId: entered ? null : toPositiveInt(v.personId) ?? null }
}

/** The body of Edit Staff. */
export const toStaffUpdateInput = (v: StaffFormValues, row: StaffRecord): StaffUpdateInput => ({ ...toFields(v, row.personSource === 1, row), id: row.id })

/** The record identity in `location.state`, or `undefined`. */
export const staffStateFromLocation = (state: unknown): StaffRecordState | undefined => {
  const id = (state as Partial<StaffRecordState> | null)?.id
  return typeof id === 'number' && id > 0 ? { id } : undefined
}

/** The check a refused confirm answer carries (a 422 holds the same shape in its `resultData`), or `undefined`. */
export const importResultFromError = (error: unknown): StaffImportResult | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const { resultData } = error.body
  if (typeof resultData !== 'object' || resultData === null || !('rows' in resultData) || !('messages' in resultData)) return undefined
  return Array.isArray(resultData.rows) && Array.isArray(resultData.messages) ? (resultData as StaffImportResult) : undefined
}
