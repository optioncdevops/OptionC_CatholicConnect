import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { SupportDataFormValues, SupportDataInput, SupportDataNode, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/DataAcquisition.types'

/** The default node of the page (the legacy tree opened on it). */
export const DEFAULT_NODE: SupportDataNode = { id: 1, label: 'Diocese Role', namePlaceholder: 'Enter diocese role' }

/** The Country node: a place name (the longer limit). */
export const COUNTRY_NODE_ID: SupportDataNodeId = 3

/** The State node: the only one with a country. */
export const STATE_NODE_ID: SupportDataNodeId = 4

/** The four nodes, in the order of the legacy tree. */
export const SUPPORT_NODES: readonly SupportDataNode[] = [
  DEFAULT_NODE,
  { id: 2, label: 'Parish Role', namePlaceholder: 'Enter parish role' },
  { id: COUNTRY_NODE_ID, label: 'Country', namePlaceholder: 'Enter country' },
  { id: STATE_NODE_ID, label: 'State', namePlaceholder: 'Enter state' },
]

/** The node of an id (an unknown id falls back to the default node). */
export const nodeOf = (id: SupportDataNodeId): SupportDataNode => SUPPORT_NODES.find((node) => node.id === id) ?? DEFAULT_NODE

/** The node of a tab key (the node id as text; an unknown key falls back to the default node). */
export const nodeOfKey = (key: string): SupportDataNode => SUPPORT_NODES.find((node) => String(node.id) === key) ?? DEFAULT_NODE

/** The query of a list from the table state: the page, the sort, the search and, for the State list only, the country filter. */
export const toSupportDataQuery = (nodeId: SupportDataNodeId, state: TableState, countryFilter: string | null): SupportDataQuery => ({
  supportDataId: nodeId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  countryId: nodeId === STATE_NODE_ID ? toPositiveInt(countryFilter) : undefined,
})

/** A new form: nothing typed, no country chosen. */
export const emptySupportData = (): SupportDataFormValues => ({ name: '', countryId: '' })

/** Fills the edit form from the API row (a state keeps its country). */
export const toFormValues = (row: SupportDataRow): SupportDataFormValues => ({ name: row.name, countryId: idToText(row.countryId) })

/** The body of an add: the node, the trimmed name and, for a state only, the country. */
export const toInput = (node: SupportDataNodeId, values: SupportDataFormValues): SupportDataInput =>
  node === STATE_NODE_ID ? { supportDataId: node, name: values.name.trim(), countryId: toPositiveInt(values.countryId) } : { supportDataId: node, name: values.name.trim() }

/** The body of an update: the same fields plus the id of the row. */
export const toUpdateInput = (node: SupportDataNodeId, id: number, values: SupportDataFormValues): SupportDataUpdateInput => ({ ...toInput(node, values), id })
