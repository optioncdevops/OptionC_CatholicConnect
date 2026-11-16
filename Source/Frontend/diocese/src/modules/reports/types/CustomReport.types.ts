import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One report of the custom report list (`CustomReportSummaryResult`). */
export interface CustomReportSummary {
  id: number
  code: string
  typeId: number
  typeName: string
  name: string
  description: string | null
}

/** One custom report with the ids of its columns in display order (`CustomReportResult`). */
export interface CustomReport {
  id: number
  code: string
  typeId: number
  typeName: string
  name: string
  description: string | null
  columnIds: number[]
}

/** One column of the server-owned catalogue. `valueKind`: 0 text, 1 date (`yyyy-MM-dd`), 2 number (right-aligned). */
export interface CustomReportColumn {
  id: number
  category: string
  label: string
  valueKind: number
}

/** The active columns of one category of a report type, in catalogue order (the grouped column picker). */
export interface CustomReportColumnGroup {
  category: string
  columns: CustomReportColumn[]
}

/** What the builder sends: the type (used by an add only, the type of a saved report never changes), the name, the description and the column ids in display order. */
export interface CustomReportInput {
  typeId: number
  name: string
  description: string | null
  columnIds: number[]
}

/** The values of the builder form: every field is text, the type and the columns are ids as text. */
export interface CustomReportFormValues {
  typeId: string
  name: string
  description: string
  columnIds: string[]
}

/** One row of a run: the values aligned with the result's `columns` (text, dates as `yyyy-MM-dd`, or `null`). */
export type CustomReportRow = (string | null)[]

/** What `RunCustomReport` answers: the headers, the rows aligned with them and the paging. There is no per-type row type. */
export interface CustomReportRunResult {
  columns: CustomReportColumn[]
  rows: CustomReportRow[]
  totalCount: number
  pageNumber: number
  pageSize: number
}

/** The query of a run: the paging, sort and search of every list and either a saved report (`reportId`) or a type with its columns (the builder preview). */
export interface CustomReportRunQuery extends PageQuery {
  reportId?: number
  typeId?: number
  columnIds?: number[]
}

/** The identity of a report screen received in `location.state`: the saved report's id and its type (both absent on an add). */
export interface CustomReportTarget {
  id?: number
  typeId?: number
}

/** The preview the builder runs: the type and the column ids (as the form holds them) captured when Preview was pressed. */
export interface CustomReportPreviewTarget {
  typeId: string
  columnIds: string[]
}
