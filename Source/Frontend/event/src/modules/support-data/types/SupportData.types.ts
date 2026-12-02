import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The eleven editable lists of Event support data (`nodeId`): 1 Location, 2 Category, 3 Event Type, 4 Status, 5 Offer Type, 6 Payment Type, 7 Task Category, 8 Ticket Type, 9 Budget Category, 10 Sponsorship Type, 11 Contact Category. */
export type SupportDataNodeId = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11

/**
 * One editable list: its id for the API, the page title (plural, also the toast title), the singular label (the "Add" button, the dialog and the
 * name field), the placeholder of the name field and the route of its menu entry (also the key of the role's access right).
 */
export interface SupportDataNode {
  id: SupportDataNodeId
  title: string
  /** The page heading when it says more than the title (Offer Types: what the two values are); the title stays the toast and file name. */
  heading?: string
  label: string
  namePlaceholder: string
  routePath: string
}

/** A row of a list (`SupportData/GetSupportData`). */
export interface SupportDataRow {
  id: number
  name: string
}

/** The row of the edit form (`SupportData/GetSupportDataById`). */
export interface SupportDataDetail extends SupportDataRow {
  nodeId: SupportDataNodeId
}

/** The query of a list: the node and the server paging (`sortBy`: `name`). */
export interface SupportDataQuery extends PageQuery {
  nodeId: SupportDataNodeId
}

/** The body of an add: the node and the name. The API knows the parish and stamps the creator; nothing else is sent. */
export interface SupportDataInput {
  nodeId: SupportDataNodeId
  name: string
}

/** The input of an update: the id of the row (sent in the query string) and the same body as an add. */
export interface SupportDataUpdateInput extends SupportDataInput {
  id: number
}

/** The values of the add and edit dialog. */
export interface SupportDataFormValues {
  name: string
}

/** A country (`SupportData/GetCountries`, read only). */
export interface CountryRow {
  id: number
  name: string
  code: string
  hasStates: boolean
}

/** A state (`SupportData/GetStates`, read only). */
export interface StateRow {
  id: number
  countryId: number
  countryName: string
  name: string
  code: string
}

/** The query of the state list: the server paging and an optional country. */
export interface StateQuery extends PageQuery {
  countryId?: number
}
