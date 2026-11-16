import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The five lists of Data Acquisition (`supportDataId`): 1 User Role, 2 Designation, 3 Education Level, 4 Program, 5 Ministries Role. */
export type SupportDataNodeId = 1 | 2 | 3 | 4 | 5

/**
 * One of the five lists of the page: its id for the API, its label (the tab, the title, the "Add" button, the name field), the placeholder of the name
 * field and whether the diocese can change it. Only User Role is editable; the other four are global lists shared by every diocese and are read only.
 */
export interface SupportDataNode {
  id: SupportDataNodeId
  label: string
  namePlaceholder: string
  editable: boolean
}

/**
 * A row of a list and of the edit form (`SupportData/GetSupportData`, `GetSupportDataById`). `educationLevelId` and `educationLevelName` are filled for a program only (node 4).
 * `isSystem` is a global role (it cannot be renamed or deleted; always true for the read only lists); `inUse`
 * means a live account holds the role (it cannot be deleted).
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

/** The body of an add: the node (always User Role) and the name. The API knows the diocese and stamps the creator; nothing else is sent. */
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
