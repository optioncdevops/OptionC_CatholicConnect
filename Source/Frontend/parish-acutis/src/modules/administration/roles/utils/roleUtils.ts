import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { RoleFormValues, RoleInput, RoleQuery, RoleRow, RoleUpdateInput } from '../types/Role.types'

/** The route of the page (menu "Role Details", feature 17); the add and edit forms are a dialog on it. */
export const ROLE_PATHS = Object.freeze({ list: '/role-details' } as const)

/** The query of the list from the table state: the page, the sort (`name`, `type`, `users`) and the search. */
export const toRoleQuery = (state: TableState): RoleQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A new form: nothing typed. */
export const emptyRole = (): RoleFormValues => ({ name: '' })

/** Fills the edit form from the API row. */
export const toFormValues = (row: RoleRow): RoleFormValues => ({ name: row.name })

/** The body of an add: the trimmed name. */
export const toInput = (values: RoleFormValues): RoleInput => ({ name: values.name.trim() })

/** The body of an update: the trimmed name plus the id of the role. */
export const toUpdateInput = (id: number, values: RoleFormValues): RoleUpdateInput => ({ ...toInput(values), id })
