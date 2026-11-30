import type { Option } from '@app/components/formControls'
import type { LegacySelectList, OneOrMany, ReportColumn, ReportRow } from './SchoolReport.types'

/**
 * Types of the ad hoc reports (legacy `Diocese.AdHocReports`): a saved definition of a report type (student, parent, staff or school),
 * its columns from the fixed catalogue of the type, its filters, a name, a category and who may see it. The definition is stored as
 * the legacy `ReportSettings` XML (Inventory H, section 7).
 */

/** The four ad hoc report types. */
export type AdHocType = 'student' | 'parent' | 'staff' | 'school'

/** One legacy ad hoc column (`Selected` is `"1"`/`"true"` when the saved report shows it). */
export interface LegacyAdHocColumn {
  Name?: string
  DatabaseName?: string
  Selected?: string
}

/** One legacy column category with its columns. */
export interface LegacyAdHocCategory {
  Name?: string
  Columns?: { AdHocColumn?: OneOrMany<LegacyAdHocColumn> }
}

/** One saved legacy filter (`Name` as the legacy page wrote it, `Value` text). */
export interface LegacyAdHocFilter {
  Name?: string
  Value?: string | null
}

/**
 * The legacy `Reports/GetAdHocPage` answer (root `AdHocPage`). A report the caller may not see answers a stub with `ID` `"0"`.
 * `Sections` and `Groups` come from the caller's own school, which a diocese login has not: only the global groups come back.
 */
export interface LegacyAdHocPage {
  ReportType?: string
  ID?: string
  VisibleTo?: string
  Name?: string | null
  Description?: string | null
  SelectedColumns?: { AdHocColumn?: OneOrMany<LegacyAdHocColumn> }
  Filters?: { AdHocFilter?: OneOrMany<LegacyAdHocFilter> }
  SchoolsAndGroups?: LegacySelectList
  Categories?: { AdHocCategory?: OneOrMany<LegacyAdHocCategory> }
  ReportCategories?: LegacySelectList
  Religions?: LegacySelectList
  Sections?: LegacySelectList
  Groups?: LegacySelectList
}

/** One column of a legacy ad hoc result (camelCase: built in C#). */
export interface LegacyAdHocResultColumn {
  name?: string | null
  databaseName?: string | null
  asRaw?: boolean | string | null
}

/**
 * The legacy ad hoc results (`GetAdHoc{Student|Staff|Parent|School}ResultsPage`): the chosen columns in order and the rows keyed by
 * `databaseName`, values in their SQL type (numbers, ISO date-times, `null`). The legacy procedure sends every column of the type in
 * each row; only the chosen ones are shown.
 */
export interface LegacyAdHocResults {
  columns?: LegacyAdHocResultColumn[] | null
  rows?: Record<string, unknown>[] | null
}

/** A column category of the builder's column picker. */
export interface AdHocColumnGroup {
  category: string
  columns: Option[]
}

/** The values of the ad hoc builder (one shape for the four types; a type uses only its own filters). */
export interface AdHocFormValues {
  name: string
  description: string
  category: string
  visibleTo: string
  /** The chosen columns' database names, in the order they were chosen (the order of the report). */
  columns: string[]
  orgOrGroupId: string
  studentTypes: string[]
  groups: string[]
  religions: string[]
  gender: string
  youngestOldest: string
  active: string
  teaches: string
  staffType: string
  religiousStatus: string
  relationship: string
  virtus: string
  schoolType: string
  customerFilter: string
}

/** The builder page: whether the saved report was found, its values and the option lists of the type. */
export interface AdHocDefinition {
  found: boolean
  name: string
  values: AdHocFormValues
  schoolOptions: Option[]
  groupOptions: Option[]
  religionOptions: Option[]
  categoryOptions: Option[]
  columnGroups: AdHocColumnGroup[]
}

/** The query string of a legacy ad hoc results call. */
export type AdHocResultsQuery = Record<string, string>

/** The body of a legacy ad hoc save (`SaveAdHocReportRequest`). */
export interface SaveAdHocReportInput {
  adHocReportId: number
  name: string
  description: string
  visibleTo: number
  adHocReportTypeId: number
  reportCategoryId: number
  reportSettings: string
}

/** The ad hoc result table. */
export interface AdHocResultTable {
  columns: ReportColumn[]
  rows: ReportRow[]
}

/** One saved ad hoc report of the list. */
export interface AdHocReportSummary {
  id: number
  name: string
  category: string
  type: AdHocType | undefined
  typeLabel: string
  description: string
}

/** The state the builder is opened with: the type, and the id of a saved report to edit. */
export interface AdHocReportState {
  type: AdHocType
  id?: number
}

/** A run: the legacy query and its number (running again asks the API again). */
export interface AdHocRun {
  query: AdHocResultsQuery
  run: number
}
