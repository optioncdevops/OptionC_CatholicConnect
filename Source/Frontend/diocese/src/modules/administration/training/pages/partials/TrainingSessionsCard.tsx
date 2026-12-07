import { useMemo, useState, type ReactNode } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard } from '@app/components/ui'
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
  /** The list-level error of the sessions (none added). */
  error?: string
  canWrite: boolean
  pageTitle: string
  /** The last part of the card: the Save and Cancel bar of the event form (rule F-21). */
  footer?: ReactNode
}

/**
 * The "Event Sessions" of the event form: the sessions are added, edited and removed here and saved with the event; at least one is
 * needed, so the last one cannot be removed (as on the legacy page). The legacy save silently keeps a removed session that has attendance.
 */
export function TrainingSessionsCard({ control, registrationStart, error, canWrite, pageTitle, footer }: TrainingSessionsCardProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'sessions', keyName: 'key' })
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: TrainingSessionFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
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
          ...(canRemove ? [{ key: 'delete', id: 'menuItemDeleteSession', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } }] : []),
        ]
      : [])),
  ], [canWrite, canRemove, remove])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PrimaryCard
        id="sectionEventSessions"
        title="Event Sessions"
        footer={footer}
        actions={canWrite ? <Button size="sm" id="btnAddSession" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Session</Button> : undefined}
      >
        <Stack gap={3}>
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
        </Stack>
      </PrimaryCard>
      <Show when={dialogOpen}>
        <TrainingSessionModal open={dialogOpen} row={editIndex === undefined ? undefined : fields[editIndex]} registrationStart={registrationStart} pageTitle={pageTitle} onSave={save} onClose={close} />
      </Show>
    </Stack>
  )
  //#endregion
}
