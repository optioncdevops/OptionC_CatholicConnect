import type { Option } from '@app/components/form'
import { intToText, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { RoleRightChanges, RoleRightInput, RoleRightRole, RoleRightRow } from '../types/RoleRight.types'
import { ROLE_RIGHT_ACCESS } from '../validators/RoleRight.validator'

/** The menu path of the page (`Event.ModuleFeature` 43). */
export const ROLE_RIGHT_PATH = '/role-rights'

/** The role picker options of the roles the API lists. */
export const toRoleOptions = (roles: readonly RoleRightRole[]): Option[] => roles.map((role) => ({ value: intToText(role.roleId), label: role.roleName }))

/** The three radio options of one page: None, Read Only and Read/Write, each with its own stable id (rule F-20). */
export const accessOptions = (featureId: number): Option[] => [
  { value: ROLE_RIGHT_ACCESS.none, id: `rdoRoleRight${intToText(featureId)}None`, label: 'None' },
  { value: ROLE_RIGHT_ACCESS.readOnly, id: `rdoRoleRight${intToText(featureId)}ReadOnly`, label: 'Read Only' },
  { value: ROLE_RIGHT_ACCESS.readWrite, id: `rdoRoleRight${intToText(featureId)}ReadWrite`, label: 'Read/Write' },
]

/** The access shown for a page: what the person chose, else what is stored. */
export const accessOf = (row: RoleRightRow, changes: RoleRightChanges): string => changes[row.featureId] ?? intToText(row.accessRight)

/** The save body: the role and the access to every page of the grid. */
export const toRoleRightInput = (roleId: number, rows: readonly RoleRightRow[], changes: RoleRightChanges): RoleRightInput => ({
  roleId,
  rights: rows.map((row) => ({ featureId: row.featureId, accessRight: toNumberOrUndefined(accessOf(row, changes)) ?? 0 })),
})
