import type { Option } from '@app/components/formControls'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { RightInput, RightRolesQuery, RightsQuery, RightsTree, SaveRightsInput, UserRightAccess, UserRightFormValues, UserRightPortalId, UserRightRow } from '../types/UserRight.types'

/** The route of the screen (legacy `/user-rights`; menu "User Rights", feature 7). */
export const USER_RIGHTS_PATH = '/user-rights'

/** The portal ids of the API: the Acutis portal is 1, the Diocese portal 2, the Parish portal 3 (the legacy numbers were Diocese 1 and Parish 2). */
export const USER_RIGHT_PORTAL = Object.freeze({ acutis: 1, diocese: 2, parish: 3 } as const)

/** The portals of the Portal select. */
export const USER_RIGHT_PORTAL_OPTIONS: readonly Option[] = [
  { value: idToText(USER_RIGHT_PORTAL.acutis), label: 'Acutis' },
  { value: idToText(USER_RIGHT_PORTAL.diocese), label: 'Diocese' },
  { value: idToText(USER_RIGHT_PORTAL.parish), label: 'Parish' },
]

/** The Acutis Admin role (`ParishAcutis.Role` 1 since script 051; it was role 36 of `dbo.Role`): the API keeps its Read/Write access to User Rights. */
export const ACUTIS_ADMIN_ROLE_ID = 1

/** The Admin role of the Parish portal (`dbo.Role` 1): the API keeps its Read/Write access to the Parish User Rights page in every parish. */
export const PARISH_ADMIN_ROLE_ID = 1

/** The User Rights feature of the Parish menu (`Parish.ModuleFeature` 16): the API refuses to lower it for the Admin role. */
export const PARISH_USER_RIGHTS_FEATURE_ID = 16

/** The User Rights feature of the Acutis menu (menu feature 7): the API refuses to lower it for the signed-in user's own role and for the Acutis Admin role. */
export const USER_RIGHTS_FEATURE_ID = 7

/** Rows of the grid shown at once: the trees are bounded (9 Acutis, 43 Diocese, about 100 Parish features), so a few pages hold one. */
export const USER_RIGHT_GRID_PAGE_SIZE = 50

/** The three choices of a page row, in the order of the legacy radios: the access, the text the radio holds, the label and the id suffix. */
const ACCESS_CHOICES = [
  { access: 1, value: '1', label: 'Read/Write', suffix: 'ReadWrite' },
  { access: 2, value: '2', label: 'Read Only', suffix: 'ReadOnly' },
  { access: 0, value: '0', label: 'Deny', suffix: 'Deny' },
] as const

/** A new form: the Acutis portal chosen, nothing else. */
export const emptyUserRights = (): UserRightFormValues => ({ portalId: idToText(USER_RIGHT_PORTAL.acutis), roleId: '', rights: [] })

/**
 * The starting form when another page opened this one for a role (`navigate(path, { state: { portalId, roleId } })`, the "User Rights" action of Data
 * Acquisition): that portal and role are chosen. A missing or unknown portal, or a role that is not a positive id, falls back to the new form.
 */
export const userRightsFromState = (state: unknown): UserRightFormValues => {
  if (typeof state !== 'object' || state === null || !('portalId' in state) || !('roleId' in state)) return emptyUserRights()
  const { portalId, roleId } = state
  const portalKnown = USER_RIGHT_PORTAL_OPTIONS.some((option) => option.value === portalId)
  const role = typeof roleId === 'string' ? toPositiveInt(roleId) : undefined
  return portalKnown && typeof portalId === 'string' && role !== undefined ? { portalId, roleId: idToText(role), rights: [] } : emptyUserRights()
}

/** The portal a select holds as the API's id (an unknown text falls back to the Acutis portal; the schema has already refused it). */
const toPortalId = (text: string): UserRightPortalId => {
  if (text === idToText(USER_RIGHT_PORTAL.diocese)) return USER_RIGHT_PORTAL.diocese
  return text === idToText(USER_RIGHT_PORTAL.parish) ? USER_RIGHT_PORTAL.parish : USER_RIGHT_PORTAL.acutis
}

/** True when the Diocese or the Parish portal is chosen: a common place (no diocese or parish is chosen, the rights of a system role apply to every one), so the page explains it. */
export const isCommonPortal = (portalText: string): boolean => toPortalId(portalText) !== USER_RIGHT_PORTAL.acutis

/** What the chosen common portal holds the rights of, in lower case for a sentence: `diocese` or `parish`. */
export const commonPortalNoun = (portalText: string): string => (toPortalId(portalText) === USER_RIGHT_PORTAL.diocese ? 'diocese' : 'parish')

/** The query of the roles of the chosen portal. */
export const toRolesQuery = (portalText: string): RightRolesQuery => ({ portalId: toPortalId(portalText) })

/** The query of the feature tree of the chosen role. */
export const toRightsQuery = (portalText: string, roleText: string): RightsQuery => ({ ...toRolesQuery(portalText), roleId: toPositiveInt(roleText) ?? 0 })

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
 * True for the User Rights row that the API refuses to lower (a preview of its 409): on the Acutis menu when the role is the signed-in user's own
 * role or the Acutis Admin role; on the Parish menu when the role is the Admin role. The Diocese portal has no such row.
 */
const isLockedFeature = (tree: RightsTree, featureId: number, ownRoleId: number | undefined): boolean => {
  if (tree.portalId === USER_RIGHT_PORTAL.acutis) return featureId === USER_RIGHTS_FEATURE_ID && (tree.roleId === ACUTIS_ADMIN_ROLE_ID || tree.roleId === ownRoleId)
  return tree.portalId === USER_RIGHT_PORTAL.parish && featureId === PARISH_USER_RIGHTS_FEATURE_ID && tree.roleId === PARISH_ADMIN_ROLE_ID
}

/**
 * The grid rows of a tree, in menu order. Each row carries its section (Category), its top-level item (Main Menu) and its child (Sub-Menu);
 * a section header is a label row, a group row shows the common access of its children, and the locked rows are marked.
 */
export const toRows = (tree: RightsTree, ownRoleId: number | undefined): UserRightRow[] => {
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
      locked: feature.canGrant && isLockedFeature(tree, feature.featureId, ownRoleId),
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

/** The body of a save: the portal, the role and the changed rights. */
export const toSaveInput = (values: UserRightFormValues): SaveRightsInput => ({
  portalId: toPortalId(values.portalId),
  roleId: toPositiveInt(values.roleId) ?? 0,
  rights: changedRights(values.rights),
})

/** True when the grid holds a row the user cannot change (the own role or the Acutis Admin role on Acutis User Rights, the Admin role on Parish User Rights). */
export const hasLockedRow = (rows: readonly UserRightRow[]): boolean => rows.some((row) => row.locked)

/** The id of the radio group of a row (`rdoAccess12`). */
export const accessGroupId = (row: UserRightRow): string => `rdoAccess${String(row.featureId)}`

/** The name of the radio group of a row: unique on the page, so the radios of two rows never join. */
export const accessGroupName = (row: UserRightRow): string => `access${String(row.featureId)}`

/** The radios of a row: Read/Write, Read Only and Deny, each with its own id (`rdoAccess12ReadWrite`); disabled for a locked row, or when the user cannot write. */
export const accessOptions = (row: UserRightRow, canWrite: boolean): Option[] =>
  ACCESS_CHOICES.map((choice) => ({ value: choice.value, label: choice.label, id: `${accessGroupId(row)}${choice.suffix}`, disabled: row.locked || !canWrite }))

/** The radio of a row that is checked: the access as text, or `null` for none (a group whose children differ). */
export const accessText = (row: UserRightRow): string | null => (row.accessRight === null ? null : String(row.accessRight))

/** The access a radio value stands for, or `undefined` for any other text. */
export const textToAccess = (text: string): UserRightAccess | undefined => ACCESS_CHOICES.find((choice) => choice.value === text)?.access
