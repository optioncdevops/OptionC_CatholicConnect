import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The seven lists of Data Acquisition (`supportDataId`): 1 Song Category, 2 User Role, 3 Study Level, 4 Program, 5 Occupation, 6 Blogs & Forums Category, 7 Blogs & Forums Tag, 8 Newsletter Category. */
export type SupportDataNodeId = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8

/**
 * One of the seven lists of the page: its id for the API, its label (the tab, the title, the "Add" button, the name field), the placeholder of
 * the name field and, when the legacy tree showed it only with a menu entry, the route of that entry (`menuRoute`).
 */
export interface SupportDataNode {
  id: SupportDataNodeId
  label: string
  namePlaceholder: string
  menuRoute?: string
}

/**
 * A row of a list and of the edit form (`SupportData/GetSupportData`, `GetSupportDataById`). `studyLevelId` and `studyLevelName` are filled for a
 * program only. `isSystem` is a global role (it cannot be renamed or deleted); `inUse` means other records refer to the row (it cannot be deleted).
 */
export interface SupportDataRow {
  id: number
  name: string
  studyLevelId: number | null
  studyLevelName: string | null
  isSystem: boolean
  inUse: boolean
}

/** A study level of the Study Level select of the Program form and of the Program list filter (`SupportData/GetStudyLevelOptions`). */
export interface StudyLevelOption {
  id: number
  name: string
}

/** The query of a list: the node, the server paging (`sortBy`: `name`, or `studyLevel` for the Program list) and, for the Program list, an optional study level. */
export interface SupportDataQuery extends PageQuery {
  supportDataId: SupportDataNodeId
  studyLevelId?: number
}

/** The body of an add: the node, the name and, for a program, its study level. The API knows the parish and stamps the creator; nothing else is sent. */
export interface SupportDataInput {
  supportDataId: SupportDataNodeId
  name: string
  studyLevelId?: number
}

/** The body of an update: the same fields plus the id of the row. */
export interface SupportDataUpdateInput extends SupportDataInput {
  id: number
}

/** The values of the add and edit dialog: the name and the study level (the id as text, empty when none is chosen). */
export interface SupportDataFormValues {
  name: string
  studyLevelId: string
}
