import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { MeetingActionItemFormRow, MeetingFormValues, MeetingLookup } from '../../types/Meeting.types'
import { MEETING_FIELD_LIMITS } from '../../validators/Meeting.validator'
import { ActionItemDialog } from './ActionItemDialog'

/** A grid row: the form row and the stable key react-hook-form gives it. */
type ActionItemGridRow = MeetingActionItemFormRow & { key: string; index: number }

export interface ActionItemsCardProps {
  control: Control<MeetingFormValues>
  responsible: MeetingLookup[]
  canWrite: boolean
  pageTitle: string
}

/** The Action Items grid of the meeting form (legacy action item rows): added, edited and removed here and saved with the meeting (at most 50). */
export function ActionItemsCard({ control, responsible, canWrite, pageTitle }: ActionItemsCardProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'actionItems', keyName: 'key' })
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: MeetingActionItemFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
  }
  //#endregion

  //#region Columns
  const rows = useMemo<ActionItemGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const columns = useMemo<ColumnDef<ActionItemGridRow>[]>(() => [
    { id: 'item', header: 'Action Item', accessorKey: 'item', enableSorting: false },
    { id: 'responsible', header: 'Responsible Person', accessorFn: (row) => row.responsibleName || '-', enableSorting: false },
    { id: 'deadline', header: 'Deadline', accessorFn: (row) => formatDate(row.deadline), enableSorting: false },
    actionsColumn<ActionItemGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditActionItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditIndex(row.index); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteActionItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } },
        ]
      : [])),
  ], [canWrite, remove])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <SecondaryCard
        title="Action Items"
        actions={canWrite && fields.length < MEETING_FIELD_LIMITS.actionItemsMax ? <Button size="sm" id="btnAddActionItem" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Action Item</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblActionItems"
          columns={columns}
          data={rows}
          getRowId={(row) => row.key}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Action Items Added"
          emptyDescription={canWrite ? 'Add the action items agreed in the meeting.' : 'No action items are recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <ActionItemDialog open={dialogOpen} row={editIndex === undefined ? undefined : fields[editIndex]} responsible={responsible} pageTitle={pageTitle} onSave={save} onClose={close} />
      </Show>
    </Stack>
  )
  //#endregion
}
