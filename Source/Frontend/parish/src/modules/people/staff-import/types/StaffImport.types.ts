import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The pending upload of the parish (Parish API `ImportBatchResult`): which file, when, by whom, and whether the parish generates the codes. */
export interface ImportBatch {
  batchId: number
  fileName: string
  uploadedAt: string
  uploadedBy: string
  isAutoCode: boolean
}

/** The pending staff upload with its counts (`StaffImportSummaryResult`). */
export interface StaffImportSummary extends ImportBatch {
  totalRows: number
  errorRows: number
}

/** One pending row of the Staff sheet as typed, with the API's message for each rule it fails (`StaffImportRowResult`); never the password. */
export interface StaffImportRow {
  rowNo: number
  errorFlags: number
  errors: string[]
  code?: string | null
  prefix?: string | null
  firstName?: string | null
  middleName?: string | null
  lastName?: string | null
  gender?: string | null
  dateOfBirth?: string | null
  bloodGroup?: string | null
  mobile?: string | null
  email?: string | null
  loginEmail?: string | null
  missionParish?: string | null
  addressLine1?: string | null
  addressLine2?: string | null
  city?: string | null
  state?: string | null
  zipCode?: string | null
  country?: string | null
}

/** The outcome of a confirm (`StaffImportCommitResult`). */
export interface StaffImportCommit {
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
