import type { Option } from '@app/components/form'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  RightDiocese, RightDiocesesQuery, RightInput, RightRolesQuery, RightsQuery, RightsTree, SaveRightsInput, UserRightAccess, UserRightFormValues, UserRightPortalId, UserRightRow,
} from '../types/UserRight.types'

/** The route of the screen (legacy `/user-rights`; menu "User Rights", feature 7). */
export const USER_RIGHTS_PATH = '/user-rights'

/** The portal ids of the API: the Acutis portal is 1, the Diocese portal 2 (the legacy numbers were Diocese 1 and Parish 2). */
export const USER_RIGHT_PORTAL = Object.freeze({ acutis: 1, diocese: 2 } as const)

/** The portals of the Portal select: the Parish portal is not offered (the Parish service has no rights table yet). */
export const USER_RIGHT_PORTAL_OPTIONS: readonly Option[] = [
  { value: idToText(USER_RIGHT_PORTAL.acutis), label: 'Acutis' },
  { value: idToText(USER_RIGHT_PORTAL.diocese), label: 'Diocese' },
]

/** The Acutis Admin role: the API keeps its Read/Write access to User Rights. */
export const ACUTIS_ADMIN_ROLE_ID = 36

/** The User Rights feature of the Acutis menu (menu feature 7): the API refuses to lower it for the signed-in user's own role and for the Acutis Admin role. */
export const USER_RIGHTS_FEATURE_ID = 7

/** Rows of the grid shown at once: the whole tree is bounded (9 Acutis, 43 Diocese features), so one page holds it. */
export const USER_RIGHT_GRID_PAGE_SIZE = 50

/** Rows of the diocese selector fetched per search (the API allows 1 to 100); the search narrows the list on the server. */
const DIOCESE_LOOKUP_PAGE_SIZE = 25

/** The three choices of a page row, in the order of the legacy radios: the access, the text the radio holds, the label and the id suffix. */
const ACCESS_CHOICES = [
  { access: 1, value: '1', label: 'Read/Write', suffix: 'ReadWrite' },
  { access: 2, value: '2', label: 'Read Only', suffix: 'ReadOnly' },
  { access: 0, value: '0', label: 'Deny', suffix: 'Deny' },
] as const

/** A new form: the Acutis portal chosen, nothing else. */
export const emptyUserRights = (): UserRightFormValues => ({ portalId: idToText(USER_RIGHT_PORTAL.acutis), dioceseId: '', roleId: '', rights: [] })

/** The portal a select holds as the API's id (an unknown text falls back to the Acutis portal; the schema has already refused it). */
const toPortalId = (text: string): UserRightPortalId => (text === idToText(USER_RIGHT_PORTAL.diocese) ? USER_RIGHT_PORTAL.diocese : USER_RIGHT_PORTAL.acutis)

/** True when the Diocese portal is chosen: the Diocese select is shown and the roles and rights are scoped to the diocese. */
export const isDiocesePortal = (portalText: string): boolean => toPortalId(portalText) === USER_RIGHT_PORTAL.diocese

/** True when the roles can be asked for: always for the Acutis portal, for the Diocese portal once a diocese is chosen. */
export const canLoadRoles = (portalText: string, dioceseText: string): boolean => !isDiocesePortal(portalText) || toPositiveInt(dioceseText) !== undefined

/** The query of the roles of the chosen portal (and diocese). */
export const toRolesQuery = (portalText: string, dioceseText: string): RightRolesQuery => ({
  portalId: toPortalId(portalText),
  dioceseId: isDiocesePortal(portalText) ? toPositiveInt(dioceseText) : undefined,
})

/** The query of the feature tree of the chosen role. */
export const toRightsQuery = (portalText: string, dioceseText: string, roleText: string): RightsQuery => ({ ...toRolesQuery(portalText, dioceseText), roleId: toPositiveInt(roleText) ?? 0 })

/** The query of the diocese selector: the first page of the dioceses whose name starts with the typed text. */
export const toDioceseQuery = (search: string, maxSearchLength: number): RightDiocesesQuery => ({
  pageNumber: 1,
  pageSize: DIOCESE_LOOKUP_PAGE_SIZE,
  search: emptyToUndefined(search)?.slice(0, maxSearchLength),
})

/** A diocese of the API as an option of the Diocese select (the name, with its code below). */
export const toDioceseOption = (diocese: RightDiocese): Option => ({ value: idToText(diocese.id), label: diocese.name, description: diocese.code ?? undefined })

/** The options of the Diocese select: the page of the search and, first, the chosen diocese when the page no longer holds it (so its name stays visible). */
export const dioceseOptions = (items: readonly RightDiocese[], selected: Option | null): Option[] => {
  const options = items.map(toDioceseOption)
  return selected && !options.some((option) => option.value === selected.value) ? [selected, ...options] : options
}

/** The line at the foot of the Diocese list when the search has more dioceses than the page shows; `undefined` when all are shown. */
export const dioceseListHint = (shown: number, total: number): string | undefined => (total > shown ? `Showing ${shown} of ${total} dioceses. Type to search by name.` : undefined)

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

/** True for the User Rights row of the Acutis menu when the role is the signed-in user's own role or the Acutis Admin role. */
const isLockedFeature = (tree: RightsTree, featureId: number, ownRoleId: number | undefined): boolean =>
  tree.portalId === USER_RIGHT_PORTAL.acutis && featureId === USER_RIGHTS_FEATURE_ID && (tree.roleId === ACUTIS_ADMIN_ROLE_ID || tree.roleId === ownRoleId)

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

/** The body of a save: the scope (the diocese only for the Diocese portal) and the changed rights. */
export const toSaveInput = (values: UserRightFormValues): SaveRightsInput => ({
  portalId: toPortalId(values.portalId),
  roleId: toPositiveInt(values.roleId) ?? 0,
  dioceseId: isDiocesePortal(values.portalId) ? toPositiveInt(values.dioceseId) : undefined,
  rights: changedRights(values.rights),
})

/** True when the grid holds a row the user cannot change (the own role, or the Acutis Admin role, on User Rights). */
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
