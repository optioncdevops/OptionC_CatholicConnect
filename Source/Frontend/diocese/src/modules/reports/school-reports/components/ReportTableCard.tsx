import { useMemo } from 'react'
import { ExternalLink } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { ReportColumn, ReportLink, ReportRow } from '../types/SchoolReport.types'

export interface ReportTableCardProps {
  /** The table's id (`tbl` plus it in PascalCase is the control id). */
  id: string
  title?: string
  columns: ReportColumn[]
  rows: ReportRow[]
  loading: boolean
  exportFileName: string
  /** The report a row opens, with the row action's label. */
  link?: ReportLink
  onOpenLink?: (row: ReportRow) => void
  /** True inside a `PagePanel` (the table takes the next card level down, F-28); false for a table that stands on the page. */
  nested?: boolean
}

/**
 * One table of a school report or of an ad hoc run (used by the report screen and the ad hoc builder). The legacy API cannot page, sort or
 * search, so the table holds the whole answer and pages, sorts, searches and exports it in the browser (client mode). The columns come
 * from the answer, so they are built here from the column list.
 */
export function ReportTableCard({ id, title, columns, rows, loading, exportFileName, link, onOpenLink, nested = false }: ReportTableCardProps) {
  //#region Columns
  const tableColumns = useMemo<ColumnDef<ReportRow>[]>(() => [
    ...columns.map((column): ColumnDef<ReportRow> => ({ id: column.key, header: column.header, accessorFn: (row) => row.cells[column.key] ?? '' })),
    ...(link && onOpenLink
      ? [actionsColumn<ReportRow>((row) => (row.link ? [{ key: 'open', id: `menuItem${toPascalCase(link.label)}`, label: link.label, icon: <Icon as={ExternalLink} />, onSelect: () => { onOpenLink(row) } }] : []))]
      : []),
  ], [columns, link, onOpenLink])
  //#endregion

  //#region Render
  const table = (
    <DataTable
      id={`tbl${toPascalCase(id)}`}
      level={nested ? (title ? 'tertiary' : 'secondary') : (title ? 'secondary' : 'primary')}
      columns={tableColumns}
      data={rows}
      getRowId={(row) => row.key}
      loading={loading}
      exportFileName={exportFileName}
      emptyTitle="No Records Found"
      emptyDescription="The school system returned no rows for these filters."
    />
  )
  if (!title) return table
  const sectionId = `section${toPascalCase(id)}`
  return nested ? <SecondaryCard id={sectionId} title={title} flush>{table}</SecondaryCard> : <PrimaryCard id={sectionId} title={title} flush>{table}</PrimaryCard>
  //#endregion
}
