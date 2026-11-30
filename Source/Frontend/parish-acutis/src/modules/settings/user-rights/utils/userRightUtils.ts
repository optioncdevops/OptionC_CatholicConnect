import { ALL_ROWS_PAGE_SIZE } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  RightDiocese, RightDiocesesQuery, RightFeature, RightInput, RightParish, RightParishesQuery, RightRolesQuery, RightsQuery, RightsTree, SaveRightsInput, UserRightAccess, UserRightFormValues,
  UserRightPortalId, UserRightRow,
} from '../types/UserRight.types'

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

/** Rows of the grid shown at once: the whole menu of the portal on one page ("All"), so no page of the menu is hidden on a second page; the trees are bounded (about 15 Acutis, 60 Diocese, 100 Parish features). */
export const USER_RIGHT_GRID_PAGE_SIZE = ALL_ROWS_PAGE_SIZE

/** The value of the "All Dioceses" and "All Parishes" options: the rights of a role for every diocese or every parish (the API's `applyToAll`). */
export const USER_RIGHT_ALL_SCOPE = 'all'

/** The first option of the Diocese select: every diocese at once (and the rights a new diocese gets). */
const ALL_DIOCESES_OPTION: Option = { value: USER_RIGHT_ALL_SCOPE, label: 'All Dioceses', description: 'Every diocese, and the rights a new diocese gets' }

/** The first option of the Parish select: the default of every parish. */
const ALL_PARISHES_OPTION: Option = { value: USER_RIGHT_ALL_SCOPE, label: 'All Parishes', description: 'The default of every parish' }

/** Rows of the diocese and parish selectors fetched per search (the API allows 1 to 100); the search narrows the list on the server. */
const LOOKUP_PAGE_SIZE = 25

/** The three choices of a page row, in the order of the legacy radios: the access, the text the radio holds, the label and the id suffix. */
const ACCESS_CHOICES = [
  { access: 1, value: '1', label: 'Read/Write', suffix: 'ReadWrite' },
  { access: 2, value: '2', label: 'Read Only', suffix: 'ReadOnly' },
  { access: 0, value: '0', label: 'Deny', suffix: 'Deny' },
] as const

/** A new form: the Acutis portal chosen, nothing else. */
export const emptyUserRights = (): UserRightFormValues => ({ portalId: idToText(USER_RIGHT_PORTAL.acutis), dioceseId: '', parishId: '', roleId: '', rights: [] })

/** The portal a select holds as the API's id (an unknown text falls back to the Acutis portal; the schema has already refused it). */
const toPortalId = (text: string): UserRightPortalId => {
  if (text === idToText(USER_RIGHT_PORTAL.diocese)) return USER_RIGHT_PORTAL.diocese
  return text === idToText(USER_RIGHT_PORTAL.parish) ? USER_RIGHT_PORTAL.parish : USER_RIGHT_PORTAL.acutis
}

/** True when the Diocese portal is chosen: the Diocese select is shown and the roles and rights are scoped to the diocese. */
export const isDiocesePortal = (portalText: string): boolean => toPortalId(portalText) === USER_RIGHT_PORTAL.diocese

/** True when the Parish portal is chosen: the Parish select is shown and the roles and rights are scoped to the parish. */
export const isParishPortal = (portalText: string): boolean => toPortalId(portalText) === USER_RIGHT_PORTAL.parish

/** True when "All Dioceses" (Diocese portal) or "All Parishes" (Parish portal) is chosen: the rights of the role for every diocese or every parish. */
export const isAllScope = (portalText: string, dioceseText: string, parishText: string): boolean =>
  (isDiocesePortal(portalText) && dioceseText === USER_RIGHT_ALL_SCOPE) || (isParishPortal(portalText) && parishText === USER_RIGHT_ALL_SCOPE)

/** True when the selector text is a chosen diocese or parish, or the "All" option. */
const isScopeChosen = (text: string): boolean => text === USER_RIGHT_ALL_SCOPE || toPositiveInt(text) !== undefined

/** True when the roles can be asked for: always for the Acutis portal, for the Diocese portal once a diocese (or all) is chosen, for the Parish portal once a parish (or all) is chosen. */
export const canLoadRoles = (portalText: string, dioceseText: string, parishText: string): boolean =>
  (!isDiocesePortal(portalText) || isScopeChosen(dioceseText)) && (!isParishPortal(portalText) || isScopeChosen(parishText))

/** The query of the roles of the chosen portal (and diocese or parish, or all of them). */
export const toRolesQuery = (portalText: string, dioceseText: string, parishText: string): RightRolesQuery => ({
  portalId: toPortalId(portalText),
  dioceseId: isDiocesePortal(portalText) ? toPositiveInt(dioceseText) : undefined,
  parishId: isParishPortal(portalText) ? toPositiveInt(parishText) : undefined,
  applyToAll: isAllScope(portalText, dioceseText, parishText) ? true : undefined,
})

/** The query of the feature tree of the chosen role. */
export const toRightsQuery = (portalText: string, dioceseText: string, parishText: string, roleText: string): RightsQuery => ({ ...toRolesQuery(portalText, dioceseText, parishText), roleId: toPositiveInt(roleText) ?? 0 })

/** The query of the diocese selector: the first page of the dioceses whose name starts with the typed text. */
export const toDioceseQuery = (search: string, maxSearchLength: number): RightDiocesesQuery => ({
  pageNumber: 1,
  pageSize: LOOKUP_PAGE_SIZE,
  search: emptyToUndefined(search)?.slice(0, maxSearchLength),
})

/** The query of the parish selector: the first page of the parishes whose name or code starts with the typed text. */
export const toParishQuery = (search: string, maxSearchLength: number): RightParishesQuery => ({
  pageNumber: 1,
  pageSize: LOOKUP_PAGE_SIZE,
  search: emptyToUndefined(search)?.slice(0, maxSearchLength),
})

/** A diocese of the API as an option of the Diocese select (the name, with its code below). */
export const toDioceseOption = (diocese: RightDiocese): Option => ({ value: idToText(diocese.id), label: diocese.name, description: diocese.code ?? undefined })

/** The options of the Diocese select: "All Dioceses" first, then the page of the search and the chosen diocese when the page no longer holds it (so its name stays visible). */
export const dioceseOptions = (items: readonly RightDiocese[], selected: Option | null): Option[] => {
  const options = [ALL_DIOCESES_OPTION, ...items.map(toDioceseOption)]
  return selected && !options.some((option) => option.value === selected.value) ? [ALL_DIOCESES_OPTION, selected, ...options.slice(1)] : options
}

/** A parish of the API as an option of the Parish select (the name, with its code and its diocese below). */
export const toParishOption = (parish: RightParish): Option => ({ value: idToText(parish.id), label: parish.name, description: joinFilled([parish.code, parish.dioceseName], ' - ') })

/** The options of the Parish select: "All Parishes" first, then the page of the search and the chosen parish when the page no longer holds it (so its name stays visible). */
export const parishOptions = (items: readonly RightParish[], selected: Option | null): Option[] => {
  const options = [ALL_PARISHES_OPTION, ...items.map(toParishOption)]
  return selected && !options.some((option) => option.value === selected.value) ? [ALL_PARISHES_OPTION, selected, ...options.slice(1)] : options
}

/** The line under the grid for all dioceses or all parishes: what a save does and what a page with no access chosen means; `undefined` for one diocese or parish. */
export const allScopeNote = (portalText: string, dioceseText: string, parishText: string): string | undefined => {
  if (!isAllScope(portalText, dioceseText, parishText)) return undefined
  return isDiocesePortal(portalText)
    ? 'A save sets the chosen access in every diocese and in the rights a new diocese gets. A page with no access selected differs between dioceses and stays as it is until you choose one.'
    : 'A save sets the chosen access as the default of every parish and replaces any value a parish set for that page itself. A page with no access selected differs between parishes and stays as it is until you choose one.'
}

/** The question asked before a save for all dioceses or all parishes (it changes every diocese or parish at once). */
export const allScopeConfirmText = (portalText: string): { title: string; message: string } =>
  isDiocesePortal(portalText)
    ? { title: 'Save For All Dioceses?', message: 'The Changed Access Rights Will Be Saved For Every Diocese And For The Rights A New Diocese Gets.' }
    : { title: 'Save For All Parishes?', message: 'The Changed Access Rights Will Be Saved As The Default Of Every Parish, Replacing The Value Any Parish Set Itself.' }

/** The line at the foot of the Parish list when the search has more parishes than the page shows; `undefined` when all are shown. */
export const parishListHint = (shown: number, total: number): string | undefined => (total > shown ? `Showing ${shown} of ${total} parishes. Type to search by name or code.` : undefined)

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

/**
 * True for the User Rights row that the API refuses to lower (a preview of its 409): on the Acutis menu when the role is the signed-in user's own
 * role or the Acutis Admin role; on the Parish menu when the role is the Admin role. The Diocese portal has no such row.
 */
const isLockedFeature = (tree: RightsTree, featureId: number, ownRoleId: number | undefined): boolean => {
  if (tree.portalId === USER_RIGHT_PORTAL.acutis) return featureId === USER_RIGHTS_FEATURE_ID && (tree.roleId === ACUTIS_ADMIN_ROLE_ID || tree.roleId === ownRoleId)
  return tree.portalId === USER_RIGHT_PORTAL.parish && featureId === PARISH_USER_RIGHTS_FEATURE_ID && tree.roleId === PARISH_ADMIN_ROLE_ID
}

/**
 * The features in the order the portal's menu shows them: headers and top-level items as the API sent them (by `SortOrder`), and every child straight under
 * its parent, in its own order (the sidebar's `buildNav` groups them the same way). The API's flat order may put a child far from its parent when the child's
 * `SortOrder` falls between other entries (the Virtual Store pages of the Parish menu do), which listed it under the wrong section and main menu. A child whose
 * parent is not in the tree stays where the API put it.
 */
const inMenuOrder = (features: readonly RightFeature[]): RightFeature[] => {
  const ids = new Set(features.map((feature) => feature.featureId))
  const isNested = (feature: RightFeature): boolean => feature.parentId !== null && feature.parentId !== feature.featureId && ids.has(feature.parentId)
  const children = new Map<number, RightFeature[]>()
  for (const feature of features) {
    if (isNested(feature) && feature.parentId !== null) children.set(feature.parentId, [...(children.get(feature.parentId) ?? []), feature])
  }
  const withChildren = (feature: RightFeature, path: ReadonlySet<number>): RightFeature[] =>
    [feature, ...(children.get(feature.featureId) ?? []).filter((child) => !path.has(child.featureId)).flatMap((child) => withChildren(child, new Set([...path, child.featureId])))]
  return features.filter((feature) => !isNested(feature)).flatMap((feature) => withChildren(feature, new Set([feature.featureId])))
}

/**
 * The grid rows of a tree, in menu order (`inMenuOrder`). Each row carries its section (Category), its top-level item (Main Menu) and its child (Sub-Menu);
 * a section header is a label row, a group row shows the common access of its children, and the locked rows are marked.
 */
export const toRows = (tree: RightsTree, ownRoleId: number | undefined): UserRightRow[] => {
  const titles = new Map(tree.features.map((feature) => [feature.featureId, feature.title]))
  const parents = new Set(tree.features.flatMap((feature) => feature.parentId ?? []))
  let category = ''
  const rows = inMenuOrder(tree.features).map((feature): UserRightRow => {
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

/** The body of a save: the scope (the diocese only for the Diocese portal, the parish only for the Parish portal, or `applyToAll` for all of them) and the changed rights. */
export const toSaveInput = (values: UserRightFormValues): SaveRightsInput => ({
  ...toRolesQuery(values.portalId, values.dioceseId, values.parishId),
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
