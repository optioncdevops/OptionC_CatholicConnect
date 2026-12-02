import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { StateQuery, SupportDataFormValues, SupportDataInput, SupportDataNode, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/SupportData.types'

/** The eleven editable lists with their menu route (the same `RoutePath` the API seeds for the menu entry). */
export const SUPPORT_NODES: readonly SupportDataNode[] = [
  { id: 1, title: 'Locations', label: 'Location', namePlaceholder: 'Enter location', routePath: '/locations' },
  { id: 2, title: 'Categories', label: 'Category', namePlaceholder: 'Enter category', routePath: '/categories' },
  { id: 3, title: 'Event Types', label: 'Event Type', namePlaceholder: 'Enter event type', routePath: '/event-types' },
  { id: 4, title: 'Statuses', label: 'Status', namePlaceholder: 'Enter status', routePath: '/statuses' },
  { id: 5, title: 'Gift Types', heading: 'Gift Types (Cash / In Kind)', label: 'Gift Type', namePlaceholder: 'Enter gift type', routePath: '/offer-types' },
  { id: 6, title: 'Payment Types', label: 'Payment Type', namePlaceholder: 'Enter payment type', routePath: '/payment-types' },
  { id: 7, title: 'Task Categories', label: 'Task Category', namePlaceholder: 'Enter task category', routePath: '/task-categories' },
  { id: 8, title: 'Ticket Types', label: 'Ticket Type', namePlaceholder: 'Enter ticket type', routePath: '/ticket-types' },
  { id: 9, title: 'Budget Categories', label: 'Budget Category', namePlaceholder: 'Enter budget category', routePath: '/budget-categories' },
  { id: 10, title: 'Sponsorship Types', label: 'Sponsorship Type', namePlaceholder: 'Enter sponsorship type', routePath: '/sponsorship-types' },
  { id: 11, title: 'Contact Categories', label: 'Contact Category', namePlaceholder: 'Enter contact category', routePath: '/contact-categories' },
]

/** The note on the read-only lists of countries and states: they are shared reference data, not edited here. */
export const READ_ONLY_LIST_NOTICE = 'This list is read only here. Countries and states are shared reference data and cannot be changed in this app.'

/** The largest page the API serves (backend rule 0.28): the country select of the state page asks for one page of this size. */
export const MAX_PAGE_SIZE = 100

/** The query of the country select of the state page: the first page of the maximum size, by name. */
export const COUNTRY_OPTIONS_QUERY: PageQuery = { pageNumber: 1, pageSize: MAX_PAGE_SIZE, sortBy: 'name', sortDescending: false }

/** The page query of the table state: the page, the sort and the search. */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of a list from the table state. */
export const toSupportDataQuery = (nodeId: SupportDataNodeId, state: TableState): SupportDataQuery => ({ nodeId, ...toPageQuery(state) })

/** The query of the state list: the table state and the chosen country (the id as text, none for all). */
export const toStateQuery = (state: TableState, countryFilter: string | null): StateQuery => ({ ...toPageQuery(state), countryId: toPositiveInt(countryFilter) })

/** A new form: nothing typed. */
export const emptySupportData = (): SupportDataFormValues => ({ name: '' })

/** Fills the edit form from the API row. */
export const toFormValues = (row: SupportDataRow): SupportDataFormValues => ({ name: row.name })

/** The body of an add: the node and the trimmed name. */
export const toInput = (nodeId: SupportDataNodeId, values: SupportDataFormValues): SupportDataInput => ({ nodeId, name: values.name.trim() })

/** The input of an update: the same fields plus the id of the row. */
export const toUpdateInput = (nodeId: SupportDataNodeId, id: number, values: SupportDataFormValues): SupportDataUpdateInput => ({ ...toInput(nodeId, values), id })
