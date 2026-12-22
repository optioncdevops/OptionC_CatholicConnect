import type { ReactNode } from 'react'
import { Text } from '@app/components/layout'
import { PrimaryCard, ReportTable, type ReportTableColumn, type ReportTableRow } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { CensusRow, CensusTable } from '../../types/CensusFigure.types'

export interface CensusFigureCardProps {
  table: CensusTable
}

/** The figure of one cell: a change is green when it rises and red when it falls; in a comparison the year reported is semibold, so the eye finds it first. */
const figureOf = (table: CensusTable, row: CensusRow, index: number): ReactNode => {
  const cell = row.cells[index]
  if (!cell) return ''
  const emphasis = cell.tone !== undefined || (table.layout === 'compare' && index === 1)
  return <Text as="span" tone={cell.tone ?? 'default'} weight={row.total || emphasis ? 'semibold' : 'normal'}>{cell.text}</Text>
}

/** One report part as a card: its title over a quiet table (the header, one row per line, the figures aligned on their right edge, the closing Total row shaded). */
export function CensusFigureCard({ table }: CensusFigureCardProps) {
  //#region Functions
  const columns: ReportTableColumn[] = table.headers.map((header, index) => ({ key: `col${String(index)}`, header, align: index === 0 ? 'start' : 'end' }))
  const rows: ReportTableRow[] = table.rows.map((row) => ({ id: row.id, total: row.total, cells: [row.label, ...row.cells.map((_, index) => figureOf(table, row, index))] }))
  //#endregion

  //#region Render
  return (
    <PrimaryCard id={`card${toPascalCase(table.key)}`} title={table.title}>
      <ReportTable id={`tbl${toPascalCase(table.key)}`} label={table.title} columns={columns} rows={rows} />
    </PrimaryCard>
  )
  //#endregion
}
