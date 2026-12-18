import { useMemo } from 'react'
import { Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Icon } from '@app/components/ui'
import { formatClockTime, formatDate } from '@app/utilities/dateFormat'
import type { MassScheduleRow } from '../../types/MassSchedule.types'

export interface MassScheduleTableProps {
  id: string
  rows: MassScheduleRow[]
  loading: boolean
  /** Opens the schedule of a row in the form; absent on the read-only page. */
  onEdit?: (row: MassScheduleRow) => void
  /** Asks to delete the schedule of a row; absent on the read-only page. */
  onDelete?: (row: MassScheduleRow) => void
  emptyDescription: string
}

/** The schedule of one church (legacy schedule grid): one row per time, with the type, the days or the date, the place, the language and the note. */
export function MassScheduleTable({ id, rows, loading, onEdit, onDelete, emptyDescription }: MassScheduleTableProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<MassScheduleRow>[]>(() => [
    { id: 'type', header: 'Type', accessorKey: 'typeName' },
    { id: 'days', header: 'Days Or Date', accessorFn: (row) => row.days ?? formatDate(row.scheduleDate) },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'time', header: 'Time', accessorFn: (row) => formatClockTime(row.startsAt), sortingFn: (a, b) => a.original.startsAt.localeCompare(b.original.startsAt) },
    { id: 'place', header: 'Place', accessorKey: 'placeName' },
    { id: 'language', header: 'Language', accessorKey: 'languageName' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false },
    ...(onEdit && onDelete
      ? [actionsColumn<MassScheduleRow>((row) => [
          { key: 'edit', id: 'menuItemEditMassSchedule', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onEdit(row) } },
          { key: 'delete', id: 'menuItemDeleteMassSchedule', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { onDelete(row) } },
        ])]
      : []),
  ], [onEdit, onDelete])
  //#endregion

  //#region Render
  return (
    <DataTable level="secondary"
      id={id}
      columns={columns}
      data={rows}
      getRowId={(row) => `${String(row.scheduleId)}-${String(row.rowNo)}`}
      loading={loading}
      exportFileName="mass-schedule"
      emptyTitle="No Mass Schedule Found"
      emptyDescription={emptyDescription}
    />
  )
  //#endregion
}