import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The four lists of Data Acquisition (`supportDataId`): 1 Diocese Role, 2 Parish Role, 3 Country, 4 State. */
export type SupportDataNodeId = 1 | 2 | 3 | 4

/** One of the four fixed lists of the page: its id for the API, its label (the tab, the title, the "Add" button, the name field) and the placeholder of the name field. */
export interface SupportDataNode {
  id: SupportDataNodeId
  label: string
  namePlaceholder: string
}

/**
 * A row of a list and of the edit form (`SupportData/GetSupportData`, `GetSupportDataById`). `countryId` and `countryName` are filled for a
 * state only. `isSystem` is a read-only role (it cannot be renamed or deleted); `inUse` means other records refer to the row (it cannot be deleted).
 */
export interface SupportDataRow {
  id: number
  name: string
  countryId: number | null
  countryName: string | null
  isSystem: boolean
  inUse: boolean
}

/** A country of the Country select of the State form and of the State list filter (`SupportData/GetCountryOptions`). */
export interface CountryOption {
  id: number
  name: string
}

/** The query of a list: the node, the server paging (`sortBy`: `name`, or `country` for the State list) and, for the State list, an optional country. */
export interface SupportDataQuery extends PageQuery {
  supportDataId: SupportDataNodeId
  countryId?: number
}

/** The body of an add: the node, the name and, for a state, its country. The API stamps the creator; nothing else is sent. */
export interface SupportDataInput {
  supportDataId: SupportDataNodeId
  name: string
  countryId?: number
}

/** The body of an update: the same fields plus the id of the row. */
export interface SupportDataUpdateInput extends SupportDataInput {
  id: number
}

/** The values of the add and edit dialog: the name and the country (the id as text, empty when none is chosen). */
export interface SupportDataFormValues {
  name: string
  countryId: string
}
