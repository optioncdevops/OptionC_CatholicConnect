import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The four registers with an Excel import. */
export type SacramentRegister = 'baptism' | 'eucharist' | 'confirmation' | 'matrimony'

/** What the import page of one register needs: its API controller and action names, its screens and its texts. */
export interface SacramentImportRegister {
  key: SacramentRegister
  /** The API controller (`BaptismImport` ...). */
  controller: string
  /** The action name part (`Baptism` in `GetBaptismTemplate` ...). */
  action: string
  /** The path of the import page. */
  path: string
  /** The path of the register list (also the feature of the rights). */
  listPath: string
  /** The page title. */
  title: string
  /** The label of the back button. */
  listLabel: string
  /** The name the downloaded template is saved under. */
  templateFileName: string
  /** The header of the code column. */
  codeLabel: string
  /** The line of the instructions that names the sheet's own columns. */
  instructions: string
}

/** The pending upload of the parish (Parish API `SacramentImportSummaryResult`): which file, when, by whom, the counts, and whether the parish generates the codes. */
export interface SacramentImportSummary {
  batchId: number
  fileName: string
  uploadedAt: string
  uploadedBy: string
  isAutoCode: boolean
  totalRows: number
  errorRows: number
}

/** One pending row as typed in the file, with the API's message for each rule it fails (`SacramentImportRowResult`). */
export interface SacramentImportRow {
  rowNo: number
  errorFlags: number
  errors: string[]
  code?: string | null
  memberCode?: string | null
  firstName?: string | null
  middleName?: string | null
  lastName?: string | null
  sacramentDate?: string | null
  spouseMemberCode?: string | null
  spouseFirstName?: string | null
  spouseLastName?: string | null
  place?: string | null
  ministerName?: string | null
}

/** The outcome of a confirm (`SacramentImportCommitResult`). */
export interface SacramentImportCommit {
  result: number
  imported: number
  skipped: number
}

/** Which pending rows a grid shows. */
export type ImportRowFilter = 'errors' | 'valid'

/** The query of a page of pending rows: the paging, the search and the filter on errors (`ImportRowQueryDTO`). */
export interface ImportRowQuery extends PageQuery {
  hasErrors?: boolean
}
