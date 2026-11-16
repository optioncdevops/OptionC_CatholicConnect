import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { SupportDataFormValues, SupportDataInput, SupportDataNode, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/DataAcquisition.types'

/** The User Role node: the diocese's own roles shown with the read only global roles; the only node the diocese can change. */
export const USER_ROLE_NODE_ID: SupportDataNodeId = 1

/** The Program node: the only one that shows an education level column. */
export const PROGRAM_NODE_ID: SupportDataNodeId = 4

/** The node an unknown id or tab key falls back to: User Role, the first node of the legacy tree. */
export const DEFAULT_NODE: SupportDataNode = { id: USER_ROLE_NODE_ID, label: 'User Role', namePlaceholder: 'Enter user role', editable: true }

/** The five nodes, in the order of the legacy tree. Designation, Education Level, Program and Ministries Role are global lists shared by every diocese, so they are read only. */
export const SUPPORT_NODES: readonly SupportDataNode[] = [
  DEFAULT_NODE,
  { id: 2, label: 'Designation', namePlaceholder: 'Enter designation', editable: false },
  { id: 3, label: 'Education Level', namePlaceholder: 'Enter education level', editable: false },
  { id: PROGRAM_NODE_ID, label: 'Program', namePlaceholder: 'Enter program', editable: false },
  { id: 5, label: 'Ministries Role', namePlaceholder: 'Enter ministries role', editable: false },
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
