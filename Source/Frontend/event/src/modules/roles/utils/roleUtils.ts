import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { OrganizationRole, RoleFormValues, RoleInput, RoleQuery } from '../types/Role.types'

/** The menu path of the page (`Event.ModuleFeature` 44). */
export const ROLE_LIST_PATH = '/roles'

/** The query of the list from the table state. */
export const toRoleQuery = (state: TableState): RoleQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A new role form: nothing typed. */
export const emptyRole = (): RoleFormValues => ({ roleName: '' })

/** Fills the edit form from the API role. */
export const toFormValues = (role: OrganizationRole): RoleFormValues => ({ roleName: role.roleName })

/** The body of an add or a rename. */
export const toRoleInput = (values: RoleFormValues): RoleInput => ({ roleName: values.roleName.trim() })
