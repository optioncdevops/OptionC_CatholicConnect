import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { Institute, InstituteFormValues, InstituteInput } from '../types/Institute.types'

/** The routes of the institute screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const INSTITUTE_PATHS = Object.freeze({
  list: '/institutes',
  add: '/add-institute',
  edit: '/edit-institute',
} as const)

/** Who manages an institute, as the Manage By select offers it (the value is the API code as text). */
export const INSTITUTE_MANAGE_BY_OPTIONS = Object.freeze([{ value: '1', label: 'Religious Men' }, { value: '2', label: 'Religious Women' }] as const)

/** The status of an institute, as the Status select offers it. */
export const INSTITUTE_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Active' }, { value: '0', label: 'Inactive' }] as const)

/** The id an edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const instituteIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query of the institute grid from the table state: the page, the sort and the search. */
export const toInstituteQuery = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The text of the Manage By column for the API code (`''` for a code the form does not know). */
export const manageByLabel = (manageBy: number): string => INSTITUTE_MANAGE_BY_OPTIONS.find((option) => option.value === String(manageBy))?.label ?? ''

/** The text of the Status column. */
export const statusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** A new form starts empty and Active, as the legacy form did not preselect a manager but defaulted the status to Active. */
export const emptyInstitute = (): InstituteFormValues => ({ code: '', name: '', manageBy: '', isActive: '1' })

/** Fills the edit form from the API record: the codes become the text of the selects. */
export const toFormValues = (institute: Institute): InstituteFormValues => ({
  code: institute.code,
  name: institute.name,
  manageBy: String(institute.manageBy),
  isActive: institute.isActive ? '1' : '0',
})

/** The body of an add or update call. */
export const toInput = (values: InstituteFormValues): InstituteInput => ({
  code: values.code.trim(),
  name: values.name.trim(),
  manageBy: toPositiveInt(values.manageBy) ?? 0,
  isActive: values.isActive === '1',
})
