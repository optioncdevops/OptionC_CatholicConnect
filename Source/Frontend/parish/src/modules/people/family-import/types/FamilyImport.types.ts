import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The pending families and members upload with its counts (Parish API `FamilyImportSummaryResult`). */
export interface FamilyImportSummary {
  batchId: number
  fileName: string
  uploadedAt: string
  uploadedBy: string
  isAutoCode: boolean
  totalFamilies: number
  familyErrorRows: number
  totalMembers: number
  memberErrorRows: number
}

/** The columns every pending row has: its sheet row number and the API's message for each rule it fails. */
export interface ImportRowBase {
  rowNo: number
  errorFlags: number
  errors: string[]
}

/** One pending row of the Families sheet as typed (`FamilyImportFamilyRowResult`). */
export interface FamilyImportFamilyRow extends ImportRowBase {
  familyRef?: string | null
  code?: string | null
  name?: string | null
  homePhone?: string | null
  email?: string | null
  missionParish?: string | null
  addressLine1?: string | null
  addressLine2?: string | null
  city?: string | null
  state?: string | null
  zipCode?: string | null
  country?: string | null
}

/** One pending row of the Members sheet as typed (`FamilyImportMemberRowResult`); never the password. */
export interface FamilyImportMemberRow extends ImportRowBase {
  familyRef?: string | null
  code?: string | null
  isHead?: string | null
  prefix?: string | null
  firstName?: string | null
  middleName?: string | null
  lastName?: string | null
  dateOfBirth?: string | null
  gender?: string | null
  hispanic?: string | null
  ethnicity?: string | null
  relationship?: string | null
  email?: string | null
  mobile?: string | null
  bloodGroup?: string | null
  maritalStatus?: string | null
  signInAccess?: string | null
  loginEmail?: string | null
}

/** The outcome of a confirm (`FamilyImportCommitResult`). */
export interface FamilyImportCommit {
  result: number
  importedFamilies: number
  importedMembers: number
  skippedFamilies: number
  skippedMembers: number
}

/** The grid of the review: the families or the members, with an error or to import. */
export type FamilyImportView = 'familyErrors' | 'familyValid' | 'memberErrors' | 'memberValid'

/** The query of a page of pending rows: the paging, the search and the filter on errors (`ImportRowQueryDTO`). */
export interface ImportRowQuery extends PageQuery {
  hasErrors?: boolean
}
