import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import type { TrainingEventFormValues, TrainingSessionFormRow } from '../../types/Training.types'
import { TRAINING_FIELD_LIMITS } from '../../validators/Training.validator'
import { TrainingSessionModal } from './TrainingSessionModal'

/** A grid row: the form row, the stable key react-hook-form gives it and its place in the form. */
type SessionGridRow = TrainingSessionFormRow & { key: string; index: number }

export interface TrainingSessionsCardProps {
  control: Control<TrainingEventFormValues>
  /** The registration start of the form (`yyyy-MM-dd`): a session cannot start before it. */
  registrationStart: string
  /** Whether the event has recorded attendance: removing a saved session then asks first (the legacy save keeps a session with attendance). */
  hasAttendance: boolean
  /** The list-level error of the sessions (none added). */
  error?: string
  canWrite: boolean
  pageTitle: string
}

/**
 * The body of the "Event Sessions" section of the event form (the page puts it in a `FormSection`, so it is one part of the form panel): the sessions are added, edited and removed here and saved with the event; at least one is
 * needed, so the last one cannot be removed (as on the legacy page). The legacy save silently keeps a removed session that has attendance, so
 * removing a saved session of an event with attendance asks first.
 */
export function TrainingSessionsCard({ control, registrationStart, hasAttendance, error, canWrite, pageTitle }: TrainingSessionsCardProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'sessions', keyName: 'key' })
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  const [toDelete, setToDelete] = useState<SessionGridRow | null>(null)
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: TrainingSessionFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
  }
  const handleConfirmDelete = () => {
    if (toDelete) remove(toDelete.index)
    setToDelete(null)
  }
  //#endregion

  //#region Columns
  const rows = useMemo<SessionGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const canRemove = fields.length > TRAINING_FIELD_LIMITS.minSessions
  const columns = useMemo<ColumnDef<SessionGridRow>[]>(() => [
    { id: 'startDateTime', header: 'Start Time', accessorKey: 'startDateTime', cell: ({ row }) => formatDateTime(row.original.startDateTime), enableSorting: false },
    { id: 'endDateTime', header: 'End Time', accessorKey: 'endDateTime', cell: ({ row }) => formatDateTime(row.original.endDateTime), enableSorting: false },
    { id: 'creditHours', header: 'Credit Hours', accessorKey: 'creditHours', enableSorting: false, meta: { align: 'right' } },
    { id: 'instructor', header: 'Instructor', accessorKey: 'instructor', enableSorting: false },
    { id: 'location', header: 'Location', accessorKey: 'location', enableSorting: false },
    actionsColumn<SessionGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditSession', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditIndex(row.index); setDialogOpen(true) } },
          ...(canRemove ? [{ key: 'delete', id: 'menuItemDeleteSession', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { if (hasAttendance && row.sessionId > 0) { setToDelete(row) } else { remove(row.index) } } }] : []),
        ]
      : [])),
  ], [canWrite, canRemove, remove, hasAttendance])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={canWrite}>
        <Row justify="end">
          <Button size="sm" id="btnAddSession" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Session</Button>
        </Row>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{error}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblTrainingSessions"
        columns={columns}
        data={rows}
        getRowId={(row) => row.key}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Sessions Added"
        emptyDescription={canWrite ? 'Add the first session of the event.' : 'The event has no session.'}
      />
      <Show when={dialogOpen}>
        <TrainingSessionModal open={dialogOpen} row={editIndex === undefined ? undefined : fields[editIndex]} otherSessions={fields.filter((_, index) => index !== editIndex)} registrationStart={registrationStart} pageTitle={pageTitle} onSave={save} onClose={close} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteSession"
        open={toDelete !== null}
        title="Delete Session"
        message="Are you sure to delete this Session? This event has recorded attendance: a session with attendance is kept by the school system, with its PD credit records."
        confirmLabel="Delete"
        tone="danger"
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
