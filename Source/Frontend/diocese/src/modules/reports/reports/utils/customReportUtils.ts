import type { ColumnDef } from '@tanstack/react-table'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { formatDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CustomReport,
  CustomReportColumn,
  CustomReportFormValues,
  CustomReportInput,
  CustomReportPreviewTarget,
  CustomReportRow,
  CustomReportRunQuery,
  CustomReportTarget,
} from '../types/CustomReport.types'
import { CUSTOM_REPORT_FIELD_LIMITS } from '../validators/CustomReport.validator'

/** The page title and toast title of the custom report screens (the menu title "Custom Report"). */
export const CUSTOM_REPORT_TITLE = 'Custom Report'

/** The routes of the custom report screens (rule F-22): the list (also the menu route that carries the feature right), the builder (add and edit) and the viewer; the id and the type travel in `location.state`. */
export const CUSTOM_REPORT_PATHS = Object.freeze({ list: '/reports/custom', add: '/add-custom-report', edit: '/edit-custom-report', view: '/view-custom-report' } as const)

/** The report types the builder offers (the value is the API type id as text): Pastor, Staff, Religious Orders Men and Religious Orders Women (scripts 873 and 874). */
export const CUSTOM_REPORT_TYPE_OPTIONS: Option[] = [
  { value: '4', label: 'Pastor' },
  { value: '5', label: 'Staff' },
  { value: '6', label: 'Religious Orders Men' },
  { value: '7', label: 'Religious Orders Women' },
]

/** The `valueKind` of a catalogue column that a table right-aligns (a number). */
const NUMBER_VALUE_KIND = 2

/** The `valueKind` of a catalogue column that holds a date (`yyyy-MM-dd`). */
const DATE_VALUE_KIND = 1

/** The name of a report type from its id, or `-` for an id the builder does not offer. */
export const customReportTypeName = (typeId: number | undefined): string =>
  CUSTOM_REPORT_TYPE_OPTIONS.find((option) => option.value === String(typeId))?.label ?? '-'

/** The identity a custom report screen received in `location.state` (`navigate(path, { state: { id, typeId } })`): the positive whole numbers it holds, or `undefined` when there is no state. */
export const customReportTargetFromState = (state: unknown): CustomReportTarget | undefined => {
  if (typeof state !== 'object' || state === null) return undefined
  const id = 'id' in state && typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
  const typeId = 'typeId' in state && typeof state.typeId === 'number' ? toPositiveInt(String(state.typeId)) : undefined
  return { id, typeId }
}

/** The list query from the table state: the page, the sort and the search. */
export const toCustomReportListQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The run query of a saved report from the table state (the viewer). */
export const toSavedRunQuery = (reportId: number, state: TableState): CustomReportRunQuery => ({ ...toCustomReportListQuery(state), reportId })

/** The run query of the builder preview from the captured type and columns and the table state; `undefined` while no preview was asked for. */
export const toPreviewRunQuery = (target: CustomReportPreviewTarget | undefined, state: TableState): CustomReportRunQuery | undefined => {
  if (!target) return undefined
  return {
    ...toCustomReportListQuery(state),
    typeId: toPositiveInt(target.typeId),
    columnIds: target.columnIds.map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined),
  }
}

/** The columns of one category as the options of its checkbox group (the value is the column id as text). */
export const toColumnOptions = (columns: readonly CustomReportColumn[]): Option[] => columns.map((column) => ({ value: String(column.id), label: column.label }))

/**
 * The selected column ids after the options of ONE category changed to `next`: the ids of other categories stay, the ones of this category that were unticked go, and the newly
 * ticked ones are appended in the order of the click, so the report shows its columns in the order the person chose them.
 */
export const applyCategorySelection = (selected: readonly string[], categoryIds: readonly string[], next: readonly string[]): string[] => {
  const kept = selected.filter((id) => !categoryIds.includes(id) || next.includes(id))
  return [...kept, ...next.filter((id) => !kept.includes(id))]
}

/** A new builder form: no type yet (or the type the screen was opened with), empty name and description, no column. */
export const emptyCustomReport = (typeId?: number): CustomReportFormValues => ({ typeId: typeId === undefined ? '' : String(typeId), name: '', description: '', columnIds: [] })

/** Fills the edit form from the API record: the type and the columns as text, the columns in display order. */
export const toCustomReportFormValues = (report: CustomReport): CustomReportFormValues => ({
  typeId: String(report.typeId),
  name: report.name,
  description: report.description ?? '',
  columnIds: report.columnIds.map(String),
})

/** The body of an add or update call: the texts trimmed, an empty description becomes `null`, the ids become numbers (the order of the columns is kept). */
export const toCustomReportInput = (values: CustomReportFormValues): CustomReportInput => ({
  typeId: toNumberOrUndefined(values.typeId) ?? 0,
  name: values.name.trim(),
  description: emptyToUndefined(values.description) ?? null,
  columnIds: values.columnIds.map((id) => toNumberOrUndefined(id)).filter((id): id is number => id !== undefined),
})

/** What a table cell of a run shows for a value: a date in the display format, any other value as it is, and `-` for a person with no value. */
const cellText = (column: CustomReportColumn, value: string | null | undefined): string => {
  if (value === null || value === undefined || value === '') return '-'
  return column.valueKind === DATE_VALUE_KIND ? formatDate(value) : value
}

/** The table columns of a run built from the headers the API answered: one column per header, reading its value from the row array at the same position (a number is right-aligned, no column sorts). */
export const toRunColumns = (columns: readonly CustomReportColumn[]): ColumnDef<CustomReportRow>[] =>
  columns.map((column, index) => ({
    id: String(column.id),
    header: column.label,
    accessorFn: (row: CustomReportRow) => cellText(column, row[index]),
    enableSorting: false,
    meta: { align: column.valueKind === NUMBER_VALUE_KIND ? 'right' : 'left' },
  }))

/** The line that says how many columns are chosen out of the most a report can hold ("3 Of 40 Columns Selected"). */
export const selectedColumnsText = (count: number): string => `${String(count)} Of ${String(CUSTOM_REPORT_FIELD_LIMITS.maxColumns)} Columns Selected`

/** The file name of the CSV export of a saved report: its code with the slashes replaced (`CR/PR/DIO-1/3` becomes `CR-PR-DIO-1-3`), or `custom-report` while the code is not loaded. */
export const customReportFileName = (code: string | undefined): string => (code === undefined ? 'custom-report' : code.replaceAll('/', '-'))

/** The lines printed under the name of a custom report: its code and its report type (`Code: CR/PR/DIO-1/3`); a missing code is skipped. */
export const customReportPrintLines = (code: string | undefined, typeName: string): string[] => [...(code ? [`Code: ${code}`] : []), `Report Type: ${typeName}`]
