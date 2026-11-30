import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { MeetingActionItemDialogValues, MeetingActionItemRow } from '../../types/Meeting.types'
import type { ActivityOwnerConfig } from '../../utils/activityUtils'
import { nextActionItemKey } from '../../utils/meetingUtils'
import { MeetingActionItemDialog } from './MeetingActionItemDialog'

export interface MeetingActionItemsCardProps {
  owner: ActivityOwnerConfig
  ownerId: number
  rows: readonly MeetingActionItemRow[]
  onChange: (rows: MeetingActionItemRow[]) => void
  /** The day of the meeting (`yyyy-MM-dd`): no deadline is before it. */
  meetingDay: string
  /** An action item can be added, edited or removed (the user may write). */
  canWrite: boolean
}

/** The action items of a meeting form: the grid and the dialog that adds or edits one. The rows live in the form and are saved together with the meeting. */
export function MeetingActionItemsCard({ owner, ownerId, rows, onChange, meetingDay, canWrite }: MeetingActionItemsCardProps) {
  //#region States
  const [editing, setEditing] = useState<string | 'new' | null>(null)
  //#endregion

  //#region Handlers
  const handleSave = (values: MeetingActionItemDialogValues, responsibleName: string) => {
    const key = editing !== null && editing !== 'new' ? editing : nextActionItemKey(rows)
    const saved: MeetingActionItemRow = { key, responsibleName, ...values }
    onChange(editing === 'new' ? [...rows, saved] : rows.map((candidate) => (candidate.key === key ? saved : candidate)))
    setEditing(null)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MeetingActionItemRow>[]>(() => [
    { id: 'item', header: 'Action Item', accessorKey: 'item' },
    { id: 'responsibleName', header: 'Responsible Person', accessorKey: 'responsibleName' },
    { id: 'deadline', header: 'Deadline', accessorFn: (row) => formatDate(row.deadline) },
    ...(canWrite
      ? [actionsColumn<MeetingActionItemRow>((row) => [
          { key: 'edit', id: 'menuItemEditActionItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row.key) } },
          { key: 'delete', id: 'menuItemDeleteActionItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { onChange(rows.filter((candidate) => candidate.key !== row.key)) } },
        ])]
      : []),
  ], [canWrite, onChange, rows])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <SecondaryCard title="Action Items" actions={canWrite ? <Button size="sm" id="btnAddMeetingActionItem" startIcon={<Icon as={Plus} />} onClick={() => { setEditing('new') }}>Add Action Item</Button> : undefined}>
        <DataTable level="tertiary" id="tblMeetingActionItems" columns={columns} data={[...rows]} getRowId={(row) => row.key} searchable={false} columnMenu={false} emptyTitle="No Action Items Added" />
      </SecondaryCard>
      <Show when={editing !== null}>
        <MeetingActionItemDialog
          owner={owner}
          ownerId={ownerId}
          row={editing === 'new' ? undefined : rows.find((candidate) => candidate.key === editing)}
          meetingDay={meetingDay}
          onSave={handleSave}
          onClose={() => { setEditing(null) }}
        />
      </Show>
    </Stack>
  )
  //#endregion
}
