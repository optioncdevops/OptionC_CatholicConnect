import type { PagedResult, PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AcutisRoleInput, AcutisRoleRow, AcutisRoleUpdateInput, DataAcquisitionListQuery, DataAcquisitionNodeId, SupportDataFormValues, SupportDataInput, SupportDataNode, SupportDataNodeId,
  SupportDataRow, SupportDataUpdateInput, UserRightsTransfer,
} from '../types/DataAcquisition.types'

/** The route of this page (its menu entry, which `useFeatureAccess` reads). */
export const DATA_ACQUISITION_PATH = '/data-acquisition'

/** The route of Role Details: the Acutis Role tab follows its rights, because the Role API checks them. */
export const ROLE_DETAILS_PATH = '/role-details'

/** The route of the User Rights page, which the "User Rights" action of a role row opens. */
export const USER_RIGHTS_PATH = '/user-rights'

/** The Acutis Role tab: the roles of this portal (Role API). It is the first tab and the one the page opens on; its rights are set on the Acutis portal (1). */
export const ACUTIS_ROLE_NODE_ID = 5

/** The Country node: a place name (the longer limit). */
export const COUNTRY_NODE_ID: SupportDataNodeId = 3

/** The State node: the only one with a country. */
export const STATE_NODE_ID: SupportDataNodeId = 4

/** The default node of the page: Acutis Role. */
export const DEFAULT_NODE: SupportDataNode = { id: ACUTIS_ROLE_NODE_ID, label: 'Acutis Role', namePlaceholder: 'Enter acutis role', rightsPortalId: '1' }

/**
 * The tabs, Acutis Role first, then the four SupportData lists in the order of the legacy tree. A Diocese Role is a system role of every diocese, so its
 * rights are set on the Diocese portal (2). The Parish Role list has no User Rights action: the Parish portal of User Rights lists the common roles (RoleType 0)
 * only, not the parish roles saved here (RoleType 2).
 */
export const SUPPORT_NODES: readonly SupportDataNode[] = [
  DEFAULT_NODE,
  { id: 1, label: 'Diocese Role', namePlaceholder: 'Enter diocese role', rightsPortalId: '2' },
  { id: 2, label: 'Parish Role', namePlaceholder: 'Enter parish role' },
  { id: COUNTRY_NODE_ID, label: 'Country', namePlaceholder: 'Enter country' },
  { id: STATE_NODE_ID, label: 'State', namePlaceholder: 'Enter state' },
]

/** The tab the page opens on: Acutis Role for a role that may read roles, else Diocese Role (the first SupportData list). */
export const firstNodeId = (canReadRoles: boolean): DataAcquisitionNodeId => (canReadRoles ? DEFAULT_NODE.id : 1)

/** True for a node the SupportData API keeps (every tab but Acutis Role). */
export const isSupportDataNode = (id: DataAcquisitionNodeId): id is SupportDataNodeId => id !== ACUTIS_ROLE_NODE_ID

/** The node of an id (an unknown id falls back to the default node). */
export const nodeOf = (id: DataAcquisitionNodeId): SupportDataNode => SUPPORT_NODES.find((node) => node.id === id) ?? DEFAULT_NODE

/** The node of a tab key (the node id as text; an unknown key falls back to the default node). */
export const nodeOfKey = (key: string): SupportDataNode => SUPPORT_NODES.find((node) => String(node.id) === key) ?? DEFAULT_NODE

/** The page, sort and search of the table state as the API reads them. */
const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the list of a tab: the page, the sort, the search and, for the State list only, the country filter. */
export const toListQuery = (nodeId: DataAcquisitionNodeId, state: TableState, countryFilter: string | null): DataAcquisitionListQuery =>
  isSupportDataNode(nodeId)
    ? { kind: 'supportData', query: { supportDataId: nodeId, ...toPageQuery(state), countryId: nodeId === STATE_NODE_ID ? toPositiveInt(countryFilter) : undefined } }
    : { kind: 'acutisRole', query: toPageQuery(state) }

/** An Acutis role as a row of the grid: a role that accounts have is in use (it cannot be deleted). */
export const fromAcutisRole = (role: AcutisRoleRow): SupportDataRow => ({ id: role.id, name: role.name, countryId: null, countryName: null, isSystem: role.isSystem, inUse: role.userCount > 0 })

/** A page of Acutis roles as a page of grid rows. */
export const fromAcutisRolePage = (page: PagedResult<AcutisRoleRow>): PagedResult<SupportDataRow> => ({ ...page, items: page.items.map(fromAcutisRole) })

/** A new form: nothing typed, no country chosen. */
export const emptySupportData = (): SupportDataFormValues => ({ name: '', countryId: '' })

/** Fills the edit form from the API row (a state keeps its country). */
export const toFormValues = (row: SupportDataRow): SupportDataFormValues => ({ name: row.name, countryId: idToText(row.countryId) })

/** The body of an add: the node, the trimmed name and, for a state only, the country. */
export const toInput = (node: SupportDataNodeId, values: SupportDataFormValues): SupportDataInput =>
  node === STATE_NODE_ID ? { supportDataId: node, name: values.name.trim(), countryId: toPositiveInt(values.countryId) } : { supportDataId: node, name: values.name.trim() }

/** The body of an update: the same fields plus the id of the row. */
export const toUpdateInput = (node: SupportDataNodeId, id: number, values: SupportDataFormValues): SupportDataUpdateInput => ({ ...toInput(node, values), id })

/** The body of an Acutis role add: the trimmed name. */
export const toAcutisRoleInput = (values: SupportDataFormValues): AcutisRoleInput => ({ name: values.name.trim() })

/** The body of an Acutis role rename: the trimmed name plus the id of the role. */
export const toAcutisRoleUpdateInput = (id: number, values: SupportDataFormValues): AcutisRoleUpdateInput => ({ ...toAcutisRoleInput(values), id })

/** What the User Rights page receives for a role row of a node that has a rights portal (undefined for any other node). */
export const toUserRightsTransfer = (node: SupportDataNode, row: SupportDataRow): UserRightsTransfer | undefined =>
  node.rightsPortalId ? { portalId: node.rightsPortalId, roleId: idToText(row.id) } : undefined
