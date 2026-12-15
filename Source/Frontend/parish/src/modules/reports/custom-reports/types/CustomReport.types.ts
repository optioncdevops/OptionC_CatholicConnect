import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The custom report types of a parish (`CustomReportType`): 1 Member, 2 Staff, 3 Family, 6 Religious Orders Men, 7 Religious Orders Women. */
export type CustomReportType = 1 | 2 | 3 | 6 | 7

/** The kind of a column's values (`CustomReportColumn.ValueKind`): 0 text, 1 date, 2 number. */
export type CustomReportValueKind = 0 | 1 | 2

/** One catalogue column of a type (`CustomReportColumnResult`). */
export interface CustomReportColumn {
  id: number
  category: string
  label: string
  columnName: string
  valueKind: CustomReportValueKind
}

/** A row of the custom report list (`CustomReportListResult`). */
export interface CustomReportListRow {
  id: number
  code: string
  reportType: CustomReportType
  name: string
  description?: string | null
  createdAt: string
  columnCount: number
}

/** A saved custom report with its columns in order (`CustomReportResult`). */
export interface CustomReport {
  id: number
  code: string
  reportType: CustomReportType
  name: string
  description?: string | null
  createdAt: string
  columns: CustomReportColumn[]
}

/** One row of a report (`CustomReportRowResult`): the id of its person or family and the values in the order of the columns. */
export interface CustomReportRow {
  id: number
  values: (string | number | null)[]
}

/** One page of a report (`CustomReportDataResult`). */
export interface CustomReportData {
  columns: CustomReportColumn[]
  rows: CustomReportRow[]
  totalCount: number
  pageNumber: number
  pageSize: number
}

/** The letterhead of a printed report (`ReportHeaderResult`). */
export interface CustomReportHeader {
  parishName: string
  addressLine1: string
  addressLine2?: string | null
  city: string
  stateName?: string | null
  zipCode: string
  countryName?: string | null
  dioceseName: string
  logo?: string | null
  logoContentType?: string | null
  printedBy?: string | null
}

/** A report ready to print (`CustomReportPrintResult`). */
export interface CustomReportPrint {
  header: CustomReportHeader
  title: string
  filterLines: string[]
  columns: CustomReportColumn[]
  rows: CustomReportRow[]
  totalCount: number
  printedOn: string
}

/** The query of the list. */
export type CustomReportQuery = PageQuery

/** The query of the preview of the builder (a report not saved yet). */
export interface CustomReportPreviewQuery {
  reportType: CustomReportType
  columnIds: number[]
  pageNumber: number
  pageSize: number
}

/** The query of one page of a saved report. */
export interface CustomReportRunQuery {
  id: number
  pageNumber: number
  pageSize: number
}

/** The add form as the API takes it (`CustomReportDTO`). */
export interface CustomReportInput {
  reportType: CustomReportType
  name: string
  description?: string
  columnIds: number[]
}

/** The edit form as the API takes it (`CustomReportUpdateDTO`). */
export interface CustomReportUpdateInput {
  id: number
  name: string
  description?: string
  columnIds: number[]
}

/** The values of the builder form: the name, the description and the chosen columns (as texts, in the order they were chosen). */
export interface CustomReportFormValues {
  name: string
  description: string
  columnIds: string[]
}
