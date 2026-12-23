import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Heading, Row, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { formatClockTime } from '@app/utilities/dateFormat'
import type { MassLookup, MassScheduleFormValues, MassTimeFormRow } from '../../types/MassSchedule.types'
import { MASS_SCHEDULE_FIELD_LIMITS } from '../../validators/MassSchedule.validator'
import { MassTimeDialog } from './MassTimeDialog'

/** A grid row: the form row and the stable key react-hook-form gives it. */
type MassTimeGridRow = MassTimeFormRow & { key: string; index: number }

export interface MassTimesCardProps {
  control: Control<MassScheduleFormValues>
  places: MassLookup[]
  languages: MassLookup[]
  canWrite: boolean
  pageTitle: string
}

/** The Times grid of the schedule form (legacy time rows): added, edited and removed here and saved with the schedule (at least one, at most 20). */
export function MassTimesCard({ control, places, languages, canWrite, pageTitle }: MassTimesCardProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'times', keyName: 'key' })
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: MassTimeFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
  }
  //#endregion

  //#region Columns
  const rows = useMemo<MassTimeGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const columns = useMemo<ColumnDef<MassTimeGridRow>[]>(() => [
    { id: 'time', header: 'Time', accessorFn: (row) => formatClockTime(row.startsAt), enableSorting: false },
    { id: 'place', header: 'Place', accessorKey: 'placeName', enableSorting: false },
    { id: 'language', header: 'Language', accessorKey: 'languageName', enableSorting: false },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note || '-', enableSorting: false },
    actionsColumn<MassTimeGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditMassTime', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditIndex(row.index); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteMassTime', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } },
        ]
      : [])),
  ], [canWrite, remove])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Row gap={3} justify="between">
        <Heading level={3}>Times</Heading>
        <Show when={canWrite && fields.length < MASS_SCHEDULE_FIELD_LIMITS.timesMax}>
          <Button size="sm" variant="outline" id="btnAddMassTime" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Time</Button>
        </Show>
      </Row>
        <DataTable level="tertiary"
          id="tblMassTimes"
          columns={columns}
          data={rows}
          getRowId={(row) => row.key}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Times Added"
          emptyDescription={canWrite ? 'Add the times of this schedule.' : 'No times are recorded.'}
        />
      <Show when={dialogOpen}>
        <MassTimeDialog open={dialogOpen} row={editIndex === undefined ? undefined : fields[editIndex]} places={places} languages={languages} pageTitle={pageTitle} canAddPlace={canWrite} onSave={save} onClose={close} />
      </Show>
    </Stack>
  )
  //#endregion
}