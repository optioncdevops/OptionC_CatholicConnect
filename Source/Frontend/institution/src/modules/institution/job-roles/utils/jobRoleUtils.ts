import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, intToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { JobRoleFormValues, JobRoleInput, JobRoleQuery, JobRoleRow } from '../types/JobRole.types'

/** The status filter of the list ('true' active, 'false' inactive; cleared = all). */
export const JOB_ROLE_STATUS_OPTIONS = [
  { value: 'true', label: 'Active' },
  { value: 'false', label: 'Inactive' },
]

/** The list query from the table state and the status filter. */
export const toJobRoleQuery = (state: TableState, status: string | null): JobRoleQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  isActive: status === null || status === '' ? undefined : status === 'true',
})

/** A new role: active, display order 0. */
export const emptyJobRole = (): JobRoleFormValues => ({ name: '', roleCategoryId: '', displayOrder: '0', isActive: true })

/** The dialog values of a stored role. */
export const toJobRoleFormValues = (row: JobRoleRow): JobRoleFormValues => ({
  name: row.name,
  roleCategoryId: idToText(row.roleCategoryId),
  displayOrder: intToText(row.displayOrder),
  isActive: row.isActive,
})

/** The body of a save. */
export const toJobRoleInput = (v: JobRoleFormValues): JobRoleInput => ({
  name: v.name.trim(),
  roleCategoryId: toPositiveInt(v.roleCategoryId) ?? 0,
  displayOrder: toNumberOrUndefined(v.displayOrder) ?? 0,
  isActive: v.isActive,
})
