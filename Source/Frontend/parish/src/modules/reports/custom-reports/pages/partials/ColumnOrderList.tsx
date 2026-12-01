import { ArrowDown, ArrowUp, X } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Icon, IconButton } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import type { CustomReportColumn } from '../../types/CustomReport.types'

export interface ColumnOrderListProps {
  /** The chosen columns, in the order of the report. */
  columns: readonly CustomReportColumn[]
  /** Moves the column at an index up (-1) or down (+1). */
  onMove: (index: number, step: -1 | 1) => void
  /** Removes the column at an index. */
  onRemove: (index: number) => void
  /** True when the caller may not change the report. */
  readOnly: boolean
}

/** The "Columns In Report" list of the builder: the chosen columns in their order, each with Move Up, Move Down and Remove (the legacy transfer list). */
export function ColumnOrderList({ columns, onMove, onRemove, readOnly }: ColumnOrderListProps) {
  //#region Render
  if (columns.length === 0) return <Text id="txtNoColumns" tone="muted">No column chosen yet. Tick the columns of the report above.</Text>
  return (
    <Stack gap={2}>
      {columns.map((column, index) => (
        <Row key={column.id} justify="between">
          <Text id={`txtChosenColumn${intToText(column.id)}`}>{`${intToText(index + 1)}. ${column.label} (${column.category})`}</Text>
          <Row gap={1}>
            <IconButton id={`ibtnMoveUp${intToText(column.id)}`} label="Move Up" icon={<Icon as={ArrowUp} />} size="sm" disabled={readOnly || index === 0} onClick={() => { onMove(index, -1) }} />
            <IconButton id={`ibtnMoveDown${intToText(column.id)}`} label="Move Down" icon={<Icon as={ArrowDown} />} size="sm" disabled={readOnly || index === columns.length - 1} onClick={() => { onMove(index, 1) }} />
            <IconButton id={`ibtnRemoveColumn${intToText(column.id)}`} label="Remove Column" icon={<Icon as={X} />} size="sm" tone="danger" disabled={readOnly} onClick={() => { onRemove(index) }} />
          </Row>
        </Row>
      ))}
    </Stack>
  )
  //#endregion
}
