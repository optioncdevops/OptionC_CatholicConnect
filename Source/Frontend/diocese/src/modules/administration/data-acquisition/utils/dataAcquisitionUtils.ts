import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { SupportDataFormValues, SupportDataInput, SupportDataNode, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/DataAcquisition.types'

/** The route of the page (legacy `/data-acquisition`; its User Rights row is read with it). */
export const DATA_ACQUISITION_PATHS = Object.freeze({ list: '/data-acquisition' } as const)

/** The User Role node: the diocese's own roles shown with the read only global roles. Keep equal to the API's `SupportDataNode.UserRole`. */
export const USER_ROLE_NODE_ID: SupportDataNodeId = 1

/** The Designation node: a global list shared by every diocese, read only. Keep equal to the API's `SupportDataNode.Designation`. */
export const DESIGNATION_NODE_ID: SupportDataNodeId = 2

/** The Education Level node: a global list shared by every diocese, read only. Keep equal to the API's `SupportDataNode.EducationLevel`. */
export const EDUCATION_LEVEL_NODE_ID: SupportDataNodeId = 3

/** The Program node: a global list, read only, and the only one that shows an education level column. Keep equal to the API's `SupportDataNode.Program`. */
export const PROGRAM_NODE_ID: SupportDataNodeId = 4

/** The Ministries Role node: a global list shared by every diocese, read only. Keep equal to the API's `SupportDataNode.MinistriesRole`. */
export const MINISTRIES_ROLE_NODE_ID: SupportDataNodeId = 5

/**
 * The News Category node (`dbo.NewsCategory`, Diocese phase 11): the diocese's own categories shown with the read only system categories. The backend adds it as the
 * next `supportDataId` after Ministries Role (5); keep this value equal to the API's `SupportDataNode.NewsCategory`.
 */
export const NEWS_CATEGORY_NODE_ID: SupportDataNodeId = 6

/**
 * The Event Category node (`dbo.ChurchEventCategory`, Diocese phase 11 step B): the diocese's own categories shown with the read only system categories. The backend adds
 * it as the next `supportDataId` after News Category (6); keep this value equal to the API's `SupportDataNode.EventCategory`.
 */
export const EVENT_CATEGORY_NODE_ID: SupportDataNodeId = 7

/**
 * The Newsletter Publication node (`dbo.NewsletterPublication`, Diocese phase 11 step C): the diocese's own publications shown with the read only system publications. The
 * backend adds it as the next `supportDataId` after Event Category (7); keep this value equal to the API's `SupportDataNode.NewsletterPublication`.
 */
export const NEWSLETTER_PUBLICATION_NODE_ID: SupportDataNodeId = 8

/**
 * The Circular Issuer node (`dbo.CircularIssuer`, Diocese phase 11 step D): the diocese's own issuers shown with the read only system issuers. The backend adds it as the
 * next `supportDataId` after Newsletter Publication (8); keep this value equal to the API's `SupportDataNode.CircularIssuer`.
 */
export const CIRCULAR_ISSUER_NODE_ID: SupportDataNodeId = 9

/**
 * The Circular Category node (`dbo.CircularCategory`, Diocese phase 11 step D): the diocese's own categories shown with the read only system categories. The backend adds
 * it as the next `supportDataId` after Circular Issuer (9); keep this value equal to the API's `SupportDataNode.CircularCategory`.
 */
export const CIRCULAR_CATEGORY_NODE_ID: SupportDataNodeId = 10

/** The node the page opens on and an unknown id or tab key falls back to: User Role, the first node of the legacy tree. */
export const DEFAULT_NODE: SupportDataNode = { id: USER_ROLE_NODE_ID, label: 'User Role', namePlaceholder: 'Enter user role', editable: true }

/**
 * The ten nodes, grouped: first the six lists the diocese edits (User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular
 * Category; their system rows stay read only), then the four global lists shared by every diocese and read only here (Designation, Education Level, Program and
 * Ministries Role), which the page marks with a Read Only badge on their tabs.
 */
export const SUPPORT_NODES: readonly SupportDataNode[] = [
  DEFAULT_NODE,
  { id: NEWS_CATEGORY_NODE_ID, label: 'News Category', namePlaceholder: 'Enter news category', editable: true },
  { id: EVENT_CATEGORY_NODE_ID, label: 'Event Category', namePlaceholder: 'Enter event category', editable: true },
  { id: NEWSLETTER_PUBLICATION_NODE_ID, label: 'Newsletter Publication', namePlaceholder: 'Enter newsletter publication', editable: true },
  { id: CIRCULAR_ISSUER_NODE_ID, label: 'Circular Issuer', namePlaceholder: 'Enter circular issuer', editable: true },
  { id: CIRCULAR_CATEGORY_NODE_ID, label: 'Circular Category', namePlaceholder: 'Enter circular category', editable: true },
  { id: DESIGNATION_NODE_ID, label: 'Designation', namePlaceholder: 'Enter designation', editable: false },
  { id: EDUCATION_LEVEL_NODE_ID, label: 'Education Level', namePlaceholder: 'Enter education level', editable: false },
  { id: PROGRAM_NODE_ID, label: 'Program', namePlaceholder: 'Enter program', editable: false },
  { id: MINISTRIES_ROLE_NODE_ID, label: 'Ministries Role', namePlaceholder: 'Enter ministries role', editable: false },
]

/** The node of an id (an unknown id falls back to the default node). */
export const nodeOf = (id: SupportDataNodeId): SupportDataNode => SUPPORT_NODES.find((node) => node.id === id) ?? DEFAULT_NODE

/** The node of a tab key (the node id as text; an unknown key falls back to the default node). */
export const nodeOfKey = (key: string): SupportDataNode => SUPPORT_NODES.find((node) => String(node.id) === key) ?? DEFAULT_NODE

/** The query of a list from the table state: the page, the sort and the search. */
export const toSupportDataQuery = (nodeId: SupportDataNodeId, state: TableState): SupportDataQuery => ({
  supportDataId: nodeId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A new form: nothing typed. */
export const emptySupportData = (): SupportDataFormValues => ({ name: '' })

/** Fills the edit form from the API row. */
export const toFormValues = (row: SupportDataRow): SupportDataFormValues => ({ name: row.name })

/** The body of an add: the node and the trimmed name. */
export const toInput = (node: SupportDataNodeId, values: SupportDataFormValues): SupportDataInput => ({ supportDataId: node, name: values.name.trim() })

/** The body of an update: the same fields plus the id of the row. */
export const toUpdateInput = (node: SupportDataNodeId, id: number, values: SupportDataFormValues): SupportDataUpdateInput => ({ ...toInput(node, values), id })
