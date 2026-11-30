/** The category of the report: 0 All, 1 Families, 2 Baptisms, 3 Confirmations, 4 Matrimonies (the API's `AuditReportCategory`). */
export type AuditReportCategory = 0 | 1 | 2 | 3 | 4

/** The query of `GetAuditReport` (`AuditReportQueryDTO`); the parish is the token's. */
export interface AuditReportQuery {
  fromYear: number
  toYear: number
  category: AuditReportCategory
}

/** One year of the report (`AuditReportYearResult`): a category not asked is null. */
export interface AuditReportYear {
  year: number
  families: number | null
  baptisms: number | null
  confirmations: number | null
  matrimonies: number | null
}

/** The values of the filters: the years and the category as texts. */
export interface AuditReportFormValues {
  fromYear: string
  toYear: string
  category: string
}
