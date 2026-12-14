import type { TableState } from '@app/components/dataTable'
import type { PrintableTableColumn } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, intToText, joinFilled, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type {
  CustomReport,
  CustomReportColumn,
  CustomReportFormValues,
  CustomReportHeader,
  CustomReportInput,
  CustomReportPreviewQuery,
  CustomReportPrint,
  CustomReportQuery,
  CustomReportRow,
  CustomReportRunQuery,
  CustomReportType,
  CustomReportUpdateInput,
} from '../types/CustomReport.types'

/** The routes of the module (the list is the `RoutePath` of menu feature 70, script 054). */
export const CUSTOM_REPORT_PATHS = Object.freeze({
  list: '/custom-reports',
  add: '/add-custom-report',
  edit: '/edit-custom-report',
  view: '/custom-report',
  print: '/custom-report-print',
} as const)

/** The report types of a parish with their words, in the order of the Create Report menu. */
export const CUSTOM_REPORT_TYPE_OPTIONS: readonly { value: CustomReportType; label: string }[] = [
  { value: 3, label: 'Family' },
  { value: 1, label: 'Member' },
  { value: 2, label: 'Staff' },
  { value: 6, label: 'Religious Orders Men' },
  { value: 7, label: 'Religious Orders Women' },
]

/** "Member", "Staff", "Family", "Religious Orders Men", "Religious Orders Women" or `''`. */
export const customReportTypeText = (reportType: number | null | undefined): string => CUSTOM_REPORT_TYPE_OPTIONS.find((option) => option.value === reportType)?.label ?? ''

/** The report type a page received in `location.state` (`{ reportType }`), or `undefined`. */
export const reportTypeFromState = (state: unknown): CustomReportType | undefined => {
  if (typeof state !== 'object' || state === null || !('reportType' in state)) return undefined
  return CUSTOM_REPORT_TYPE_OPTIONS.find((option) => option.value === state.reportType)?.value
}

/** The report id a page received in `location.state` (`{ id }`), or `undefined`. */
export const customReportIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' && Number.isSafeInteger(state.id) && state.id > 0 ? state.id : undefined
}

/** The query of one page of the list. */
export const toCustomReportQuery = (state: TableState): CustomReportQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of one page of the preview: the type, the chosen columns in order and the page of the table. */
export const toPreviewQuery = (reportType: CustomReportType, columnIds: readonly string[], state: TableState): CustomReportPreviewQuery => ({
  reportType,
  columnIds: columnIds.map((id) => toNumberOrUndefined(id)).filter((id): id is number => id !== undefined),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
})

/** The query of one page of a saved report. */
export const toRunQuery = (id: number, state: TableState): CustomReportRunQuery => ({ id, pageNumber: state.pageIndex + 1, pageSize: state.pageSize })

/** The catalogue columns grouped by category in the catalogue's order, each as a checkbox option. */
export const columnGroups = (columns: readonly CustomReportColumn[]): { category: string; options: { value: string; label: string }[] }[] => {
  const groups: { category: string; options: { value: string; label: string }[] }[] = []
  for (const column of columns) {
    let group = groups.find((item) => item.category === column.category)
    if (!group) {
      group = { category: column.category, options: [] }
      groups.push(group)
    }
    group.options.push({ value: intToText(column.id), label: column.label })
  }
  return groups
}

/** The chosen columns in their order, with their labels (an id missing from the catalogue is left out). */
export const chosenColumns = (columnIds: readonly string[], columns: readonly CustomReportColumn[]): CustomReportColumn[] =>
  columnIds.map((id) => columns.find((column) => intToText(column.id) === id)).filter((column): column is CustomReportColumn => column !== undefined)

/** The chosen columns with one moved up (-1) or down (+1); the list is unchanged at its ends. */
export const moveColumn = (columnIds: readonly string[], index: number, step: -1 | 1): string[] => {
  const target = index + step
  if (index < 0 || index >= columnIds.length || target < 0 || target >= columnIds.length) return [...columnIds]
  const next = [...columnIds]
  ;[next[index], next[target]] = [next[target] ?? '', next[index] ?? '']
  return next
}

/** The empty builder form. */
export const emptyCustomReport = (): CustomReportFormValues => ({ name: '', description: '', columnIds: [] })

/** The builder form of a saved report. */
export const toCustomReportFormValues = (report: CustomReport): CustomReportFormValues => ({
  name: report.name,
  description: report.description ?? '',
  columnIds: report.columns.map((column) => intToText(column.id)),
})

/** The chosen column ids as numbers, in order. */
const toColumnIds = (columnIds: readonly string[]): number[] => columnIds.map((id) => toNumberOrUndefined(id)).filter((id): id is number => id !== undefined)

/** The add form as the API takes it. */
export const toCustomReportInput = (reportType: CustomReportType, values: CustomReportFormValues): CustomReportInput => ({
  reportType,
  name: values.name.trim(),
  description: emptyToUndefined(values.description),
  columnIds: toColumnIds(values.columnIds),
})

/** The edit form as the API takes it. */
export const toCustomReportUpdateInput = (id: number, values: CustomReportFormValues): CustomReportUpdateInput => ({
  id,
  name: values.name.trim(),
  description: emptyToUndefined(values.description),
  columnIds: toColumnIds(values.columnIds),
})

/** The text of a value by the kind of its column: a date as the display date, a number as its digits, text as it is; `''` when empty. */
export const customReportCell = (value: string | number | null | undefined, column: CustomReportColumn): string => {
  if (value === null || value === undefined) return ''
  if (column.valueKind === 1) return typeof value === 'string' ? formatDate(value) : ''
  if (column.valueKind === 2) return typeof value === 'number' ? intToText(value) : ''
  return typeof value === 'string' ? value : intToText(value)
}

/** The print columns of a report (one per chosen column; numbers at the end). */
export const customReportPrintColumns = (columns: readonly CustomReportColumn[]): PrintableTableColumn<CustomReportRow>[] =>
  columns.map((column, index) => ({ key: intToText(column.id), header: column.label, align: column.valueKind === 2 ? 'end' : 'start', cell: (row: CustomReportRow) => customReportCell(row.values[index], column) }))

/** The letterhead lines of a print: the parish, its address, the diocese. */
export const customReportLetterhead = (header: CustomReportHeader): string[] => [
  header.parishName,
  joinFilled([header.addressLine1, header.addressLine2, header.city, header.stateName, header.zipCode, header.countryName]),
  header.dioceseName,
]

/** The line under a print: the time it was read (local time) and the caller. */
export const customReportPrintedLine = (print: CustomReportPrint): string =>
  print.header.printedBy ? `Printed On ${formatDateTime(print.printedOn)} By ${print.header.printedBy}` : `Printed On ${formatDateTime(print.printedOn)}`

/** The name of the Excel file of a report. */
export const customReportFileName = (name: string): string => `${name}.xlsx`
