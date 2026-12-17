import type { Option } from '@app/components/formControls'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { idToText } from '@app/utilities/valueConvert'
import type { RightInput, RightRole, RightsQuery, RightsTree, SaveRightsInput, UserRightAccess, UserRightFormValues, UserRightRow } from '../types/UserRight.types'

/** The route of the screen (legacy `/user-rights`; menu "User Rights", feature 3). */
export const USER_RIGHTS_PATH = '/user-rights'

/** The User Rights feature of the Diocese menu (menu feature 3): the API refuses to lower it for a role the signed-in user holds (and for the Admin role, a system role this page shows read only). */
export const USER_RIGHTS_FEATURE_ID = 3

/** Rows of the grid shown at once: the whole tree is bounded (about 100 features), so one page holds it. */
export const USER_RIGHT_GRID_PAGE_SIZE = 150

/** The three choices of a page row, in the order of the legacy radios: the access, the text the radio holds, the label and the id suffix. */
const ACCESS_CHOICES = [
  { access: 1, value: '1', label: 'Read/Write', suffix: 'ReadWrite' },
  { access: 2, value: '2', label: 'Read Only', suffix: 'ReadOnly' },
  { access: 0, value: '0', label: 'Deny', suffix: 'Deny' },
] as const

/** A new form: no role chosen, no rows. */
export const emptyUserRights = (): UserRightFormValues => ({ roleId: '', rights: [] })

/** The query of the feature tree of the chosen role. */
export const toRightsQuery = (roleText: string): RightsQuery => ({ roleId: toPositiveInt(roleText) ?? 0 })

/** The common access of the page rows under a group, or null when they differ (or there are none): what the group's radios show. */
const commonAccess = (children: readonly UserRightRow[]): UserRightAccess | null => {
  const first = children[0]?.accessRight ?? null
  return first !== null && children.every((child) => child.accessRight === first) ? first : null
}

/** Recomputes what the group rows show from their children (a group holds no right of its own). */
const withGroupAccess = (rows: UserRightRow[]): UserRightRow[] =>
  rows.map((row) => {
    if (row.canGrant || !row.hasChildren) return row
    return { ...row, accessRight: commonAccess(rows.filter((child) => child.parentId === row.featureId && child.canGrant)) }
  })

/**
 * True for the User Rights row when the role is one the signed-in user holds. The Admin role is a system role (no diocese), whose whole grid is read only here,
 * so it needs no lock of its own; the API still refuses to lower it.
 */
const isLockedFeature = (tree: RightsTree, featureId: number, ownRoleIds: readonly number[]): boolean =>
  featureId === USER_RIGHTS_FEATURE_ID && ownRoleIds.includes(tree.roleId)

/**
 * The grid rows of a tree, in menu order. Each row carries its section (Category), its top-level item (Main Menu) and its child (Sub-Menu);
 * a section header is a label row, a group row shows the common access of its children, and the locked rows are marked.
 */
export const toRows = (tree: RightsTree, ownRoleIds: readonly number[]): UserRightRow[] => {
  const titles = new Map(tree.features.map((feature) => [feature.featureId, feature.title]))
  const parents = new Set(tree.features.flatMap((feature) => feature.parentId ?? []))
  let category = ''
  const rows = tree.features.map((feature): UserRightRow => {
    if (feature.kind === 0) category = feature.title
    const access = feature.canGrant ? feature.accessRight : null
    return {
      featureId: feature.featureId,
      parentId: feature.parentId,
      title: feature.title,
      kind: feature.kind,
      canGrant: feature.canGrant,
      hasChildren: parents.has(feature.featureId),
      category,
      mainMenu: feature.kind === 1 ? feature.title : feature.kind === 2 ? titles.get(feature.parentId ?? 0) ?? '' : '',
      subMenu: feature.kind === 2 ? feature.title : '',
      accessRight: access,
      savedAccessRight: access,
      locked: feature.canGrant && isLockedFeature(tree, feature.featureId, ownRoleIds),
    }
  })
  return withGroupAccess(rows)
}

/**
 * Sets the access of one row; a row with children (a group, or a page with sub-pages) also sets every page under it (the legacy
 * parent-to-children copy, a UI helper only: the server does not cascade). A locked row is never changed.
 */
export const applyAccess = (rows: UserRightRow[], featureId: number, access: UserRightAccess): UserRightRow[] =>
  withGroupAccess(
    rows.map((row) => {
      const isTarget = row.featureId === featureId
      const isChild = row.parentId === featureId
      return row.canGrant && !row.locked && (isTarget || isChild) ? { ...row, accessRight: access } : row
    }),
  )

/** The rows as they were last saved: every unsaved choice is dropped. */
export const discardChanges = (rows: UserRightRow[]): UserRightRow[] => withGroupAccess(rows.map((row) => (row.canGrant ? { ...row, accessRight: row.savedAccessRight } : row)))

/** The rows after a successful save: what is shown is now what is stored. */
export const commitChanges = (rows: UserRightRow[]): UserRightRow[] => rows.map((row) => (row.canGrant ? { ...row, savedAccessRight: row.accessRight } : row))

/** The rights that differ from the stored ones: only page rows (never a header or a group) and only what the user changed. */
export const changedRights = (rows: readonly UserRightRow[]): RightInput[] =>
  rows.flatMap((row) => (row.canGrant && row.accessRight !== null && row.accessRight !== row.savedAccessRight ? [{ featureId: row.featureId, accessRight: row.accessRight }] : []))

/** The body of a save: the role and the changed rights. */
export const toSaveInput = (values: UserRightFormValues): SaveRightsInput => ({ roleId: toPositiveInt(values.roleId) ?? 0, rights: changedRights(values.rights) })

/** True when the grid holds a row the user cannot change (the User Rights row of a role the user holds). */
export const hasLockedRow = (rows: readonly UserRightRow[]): boolean => rows.some((row) => row.locked)

/** The id of the radio group of a row (`rdoAccess12`). */
export const accessGroupId = (row: UserRightRow): string => `rdoAccess${String(row.featureId)}`

/** The radios of a row: Read/Write, Read Only and Deny, each with its own id (`rdoAccess12ReadWrite`); disabled for a locked row, or when the user cannot write. */
export const accessOptions = (row: UserRightRow, canWrite: boolean): Option[] =>
  ACCESS_CHOICES.map((choice) => ({ value: choice.value, label: choice.label, id: `${accessGroupId(row)}${choice.suffix}`, disabled: row.locked || !canWrite }))

/** The radio of a row that is checked: the access as text, or `null` for none (a group whose children differ). */
export const accessText = (row: UserRightRow): string | null => (row.accessRight === null ? null : String(row.accessRight))

/** The access a radio value stands for, or `undefined` for any other text. */
export const textToAccess = (text: string): UserRightAccess | undefined => ACCESS_CHOICES.find((choice) => choice.value === text)?.access

/**
 * The options of the Role select: the diocese's own roles first (they can be edited here), then the system roles, marked read only (their rights are set in the
 * Acutis portal). Each group keeps the API's order (by name).
 */
export const toRoleOptions = (roles: readonly RightRole[]): Option[] =>
  [...roles.filter((role) => !role.isSystem), ...roles.filter((role) => role.isSystem)].map((role) => ({
    value: idToText(role.id),
    label: role.name,
    description: role.isSystem ? 'System role, read only' : 'Role of this diocese',
  }))

/** The options of the Category filter: the section headers of the menu, in menu order. */
export const rightCategoryOptions = (rows: readonly UserRightRow[]): Option[] =>
  rows.filter((row) => row.kind === 0).map((row) => ({ value: row.category, label: row.category }))

/** The options of the Main Menu filter: the top-level items of the chosen category (of every category when none is chosen), in menu order. */
export const rightMainMenuOptions = (rows: readonly UserRightRow[], category: string): Option[] =>
  rows.filter((row) => row.kind === 1 && (category === '' || row.category === category)).map((row) => ({ value: idToText(row.featureId), label: row.mainMenu }))

/**
 * The rows the grid shows for the Category and Main Menu filters (empty = all): a category keeps its header and every row under it; a main menu keeps the item
 * and its sub-pages. The search box of the grid then filters these rows. The form still holds every row, so a change made while filtered is kept.
 */
export const filterRightRows = (rows: readonly UserRightRow[], category: string, mainMenuId: string): UserRightRow[] =>
  rows.filter((row) => {
    if (category !== '' && row.category !== category) return false
    if (mainMenuId === '') return true
    return idToText(row.featureId) === mainMenuId || idToText(row.parentId) === mainMenuId
  })
