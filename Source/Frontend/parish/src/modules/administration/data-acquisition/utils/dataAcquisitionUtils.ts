import type { TableState } from '@app/components/dataTable'
import type { MenuEntry } from '@app/types/session'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { SupportDataFormValues, SupportDataInput, SupportDataNode, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/DataAcquisition.types'

/** The User Role node: the parish's own roles shown with the read-only global roles (the shorter name limit). */
export const USER_ROLE_NODE_ID: SupportDataNodeId = 2

/** The Program node: the only one with a study level. */
export const PROGRAM_NODE_ID: SupportDataNodeId = 4

/** The Study Level list (its rows are the study levels a program belongs to; the + of the Add Program dialog adds to it). */
export const STUDY_LEVEL_NODE_ID: SupportDataNodeId = 3

/** The node an unknown id or tab key falls back to: User Role, the first node every role can see. */
export const DEFAULT_NODE: SupportDataNode = { id: USER_ROLE_NODE_ID, label: 'User Role', namePlaceholder: 'Enter user role' }

/**
 * The eight nodes: the seven of the legacy tree, then Newsletter Category (shown when the role's menu has Newsletters). Song Category and the two Blogs & Forums lists were shown only when the role's menu had the
 * Song Library, Blogs or Forums entry (`menuRoute`); the other four are always shown.
 */
export const SUPPORT_NODES: readonly SupportDataNode[] = [
  { id: 1, label: 'Song Category', namePlaceholder: 'Enter song category', menuRoute: '/song-library' },
  DEFAULT_NODE,
  { id: STUDY_LEVEL_NODE_ID, label: 'Study Level', namePlaceholder: 'Enter study level' },
  { id: PROGRAM_NODE_ID, label: 'Program', namePlaceholder: 'Enter program' },
  { id: 5, label: 'Occupation', namePlaceholder: 'Enter occupation' },
  { id: 6, label: 'Blogs & Forums Category', namePlaceholder: 'Enter category', menuRoute: '/blogs' },
  { id: 7, label: 'Blogs & Forums Tag', namePlaceholder: 'Enter tag', menuRoute: '/blogs' },
  { id: 8, label: 'Newsletter Category', namePlaceholder: 'Enter newsletter category', menuRoute: '/newsletters' },
]

/** The routes that reveal the Blogs & Forums nodes: either entry of the role's menu is enough. */
const BLOG_ROUTES: readonly string[] = ['/blogs', '/forums']

/**
 * The nodes the signed-in role can see: a node without `menuRoute` always; a node with one only when the menu has that route (the Blogs & Forums
 * nodes accept either the Blogs or the Forums entry). An empty menu (prototype mode) shows every node.
 */
export const visibleNodes = (menu: MenuEntry[]): SupportDataNode[] => {
  if (menu.length === 0) return [...SUPPORT_NODES]
  const routes = new Set(menu.map((entry) => entry.routePath))
  return SUPPORT_NODES.filter((node) => node.menuRoute === undefined || (node.menuRoute === '/blogs' ? BLOG_ROUTES.some((route) => routes.has(route)) : routes.has(node.menuRoute)))
}

/** The node of an id (an unknown id falls back to the default node). */
export const nodeOf = (id: SupportDataNodeId): SupportDataNode => SUPPORT_NODES.find((node) => node.id === id) ?? DEFAULT_NODE

/** The node of a tab key (the node id as text; an unknown key falls back to the default node). */
export const nodeOfKey = (key: string): SupportDataNode => SUPPORT_NODES.find((node) => String(node.id) === key) ?? DEFAULT_NODE

/** The query of a list from the table state: the page, the sort, the search and, for the Program list only, the study level filter. */
export const toSupportDataQuery = (nodeId: SupportDataNodeId, state: TableState, studyLevelFilter: string | null): SupportDataQuery => ({
  supportDataId: nodeId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  studyLevelId: nodeId === PROGRAM_NODE_ID ? toPositiveInt(studyLevelFilter) : undefined,
})

/** A new form: nothing typed, no study level chosen. */
export const emptySupportData = (): SupportDataFormValues => ({ name: '', studyLevelId: '' })

/** Fills the edit form from the API row (a program keeps its study level). */
export const toFormValues = (row: SupportDataRow): SupportDataFormValues => ({ name: row.name, studyLevelId: idToText(row.studyLevelId) })

/** The body of an add: the node, the trimmed name and, for a program only, the study level. */
export const toInput = (node: SupportDataNodeId, values: SupportDataFormValues): SupportDataInput =>
  node === PROGRAM_NODE_ID ? { supportDataId: node, name: values.name.trim(), studyLevelId: toPositiveInt(values.studyLevelId) } : { supportDataId: node, name: values.name.trim() }

/** The body of an update: the same fields plus the id of the row. */
export const toUpdateInput = (node: SupportDataNodeId, id: number, values: SupportDataFormValues): SupportDataUpdateInput => ({ ...toInput(node, values), id })
