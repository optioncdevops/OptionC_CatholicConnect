import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * The ten lists of Data Acquisition (`supportDataId`): 1 User Role, 2 Designation, 3 Education Level, 4 Program, 5 Ministries Role, 6 News Category, 7 Event Category,
 * 8 Newsletter Publication, 9 Circular Issuer, 10 Circular Category.
 */
export type SupportDataNodeId = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10

/**
 * One of the ten lists of the page: its id for the API, its label (the tab, the title, the "Add" button, the name field), the placeholder of the name
 * field and whether the diocese can change it. User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category are editable
 * (their system rows stay read only); the other four are global lists shared by every diocese and are read only.
 */
export interface SupportDataNode {
  id: SupportDataNodeId
  label: string
  namePlaceholder: string
  editable: boolean
}

/**
 * A row of a list and of the edit form (`SupportData/GetSupportData`, `GetSupportDataById`). `educationLevelId` and `educationLevelName` are filled for a program only (node 4).
 * `isSystem` is a global role, a system news or event category, a system newsletter publication or a system circular issuer or category (it cannot be renamed or
 * deleted; always true for the read only lists); `inUse` means a live account holds the role, a news item or an event uses the category, a newsletter uses the
 * publication, or a circular uses the issuer or the category (it cannot be deleted).
 */
export interface SupportDataRow {
  id: number
  name: string
  educationLevelId: number | null
  educationLevelName: string | null
  isSystem: boolean
  inUse: boolean
}

/** The query of a list: the node and the server paging (`sortBy`: `name`, or `educationLevel` for the Program list; the API whitelists both). */
export interface SupportDataQuery extends PageQuery {
  supportDataId: SupportDataNodeId
}

/** The body of an add: the node (User Role, News Category, Event Category, Newsletter Publication, Circular Issuer or Circular Category) and the name. The API knows the diocese and stamps the creator; nothing else is sent. */
export interface SupportDataInput {
  supportDataId: SupportDataNodeId
  name: string
}

/** The body of an update: the same fields plus the id of the row. */
export interface SupportDataUpdateInput extends SupportDataInput {
  id: number
}

/** The values of the add and edit dialog: the name. */
export interface SupportDataFormValues {
  name: string
}
