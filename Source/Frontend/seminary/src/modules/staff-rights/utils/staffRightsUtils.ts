import { splitList, toPositiveInt } from '@app/utilities/valueConvert'
import type { UserRightInput, UserRightResultRow, UserRightRow } from '../types/StaffRights.types'

/** The title of Administration > Staff Rights (menu feature 12). */
export const STAFF_RIGHTS_TITLE = 'Staff Rights'

/**
 * The menus a staff member is ticked for in User Rights: the staff features of Seminary.ModuleFeature (ids 1 to 9, `SeminaryFeature` of the API). The Administration
 * pages (10 to 14) follow the Administration permission group, not a tick.
 */
export const RIGHT_FEATURES: readonly { id: number; label: string }[] = [
  { id: 1, label: 'Dashboard' }, { id: 2, label: 'Admissions' }, { id: 3, label: 'User Details' }, { id: 4, label: 'Formation' }, { id: 5, label: 'Evaluations' },
  { id: 6, label: 'Academics' }, { id: 7, label: 'Internships' }, { id: 8, label: 'Milestones' }, { id: 9, label: 'Reports' },
]

const RIGHT_FEATURE_IDS = RIGHT_FEATURES.map((feature) => feature.id)

/** The roles of a staff member as one label for the matrix ("Admin, Formator"); empty when no role is given yet. */
const roleLabel = (staff: { isAdmin: boolean; isFormator: boolean; isFaculty: boolean }): string =>
  [staff.isAdmin ? 'Admin' : '', staff.isFormator ? 'Formator' : '', staff.isFaculty ? 'Faculty' : ''].filter((role) => role !== '').join(', ')

const toIds = (text: string): number[] => splitList(text).map((part) => toPositiveInt(part)).filter((id): id is number => id !== undefined)

/** The answer of `Staff/GetUserRights` as the matrix edits it. */
export const toUserRightRows = (rows: readonly UserRightResultRow[]): UserRightRow[] => rows.map((row) => ({
  staffId: row.staffId, name: row.name, roleLabel: roleLabel(row), administrator: row.isAdministrator, featureIds: toIds(row.featureIds),
  readOnlyFeatureIds: toIds(row.readOnlyFeatureIds), confidential: row.hasConfidentialDocuments,
}))

/** A line of `Staff/SaveUserRights`: a read-only right is kept only while its menu stays ticked. */
export const toUserRightInput = (row: UserRightRow): UserRightInput => ({
  staffId: row.staffId, featureIds: row.featureIds, readOnlyFeatureIds: row.readOnlyFeatureIds.filter((id) => row.featureIds.includes(id)), confidential: row.confidential,
})

/** A row of the matrix with one menu ticked or cleared. */
export const toggleRight = (row: UserRightRow, featureId: number, on: boolean): UserRightRow =>
  ({ ...row, featureIds: on ? RIGHT_FEATURE_IDS.filter((id) => id === featureId || row.featureIds.includes(id)) : row.featureIds.filter((id) => id !== featureId) })

/** A row of the matrix with every menu ticked or cleared. */
export const setAllRights = (row: UserRightRow, on: boolean): UserRightRow => ({ ...row, featureIds: on ? [...RIGHT_FEATURE_IDS] : [] })

/** True when every menu of the row is ticked. */
export const hasAllRights = (row: UserRightRow): boolean => RIGHT_FEATURE_IDS.every((id) => row.featureIds.includes(id))
