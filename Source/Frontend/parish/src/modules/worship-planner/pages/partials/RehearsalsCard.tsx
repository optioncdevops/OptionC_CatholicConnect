import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteRehearsal, useRehearsals } from '../../hooks/useWorshipPlanner'
import type { RehearsalRow, WorshipSetting } from '../../types/WorshipPlanner.types'
import { rehearsalStatusLabel, timeRange } from '../../utils/worshipPlannerUtils'
import { RehearsalDialog } from './RehearsalDialog'

export interface RehearsalsCardProps {
  serviceId: number
  defaults?: WorshipSetting
  canWrite: boolean
  pageTitle: string
}

/** The Rehearsals tab of a service (legacy `view-rehersal/:serviceId`): the rehearsals by date, each of one schedule item. */
export function RehearsalsCard({ serviceId, defaults, canWrite, pageTitle }: RehearsalsCardProps) {
  //#region Hooks
  const rehearsals = useRehearsals(serviceId)
  const remove = useDeleteRehearsal()
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<RehearsalRow>()
  const [toDelete, setToDelete] = useState<RehearsalRow | null>(null)
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditing(undefined) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<RehearsalRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'rehearsalDate', header: 'Rehearsal Date', accessorFn: (row) => formatDate(row.rehearsalDate) },
    { id: 'time', header: 'Time', accessorFn: (row) => timeRange(row.startsAt, row.endsAt), enableSorting: false },
    { id: 'item', header: 'Schedule', accessorKey: 'itemTitle' },
    { id: 'status', header: 'Status', accessorFn: (row) => rehearsalStatusLabel(row.statusId) },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    actionsColumn<RehearsalRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditRehearsal', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteRehearsal', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={rehearsals.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(rehearsals.error)}</Alert>
      </Show>
      <SecondaryCard title="Rehearsals" actions={canWrite ? <Button size="sm" id="btnAddRehearsal" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(undefined); setDialogOpen(true) }}>Add Rehearsal</Button> : undefined}>
        <DataTable
          level="tertiary"
          id="tblRehearsals"
          columns={columns}
          data={rehearsals.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={rehearsals.isLoading || rehearsals.isFetching}
          searchPlaceholder="Search the rehearsals"
          exportFileName="rehearsals"
          emptyTitle="No Rehearsals Found"
          emptyDescription={canWrite ? 'Add a schedule item first, then its rehearsals.' : 'No rehearsals are recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <RehearsalDialog serviceId={serviceId} row={editing} defaults={defaults} pageTitle={pageTitle} onClose={close} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteRehearsal"
        open={toDelete !== null}
        title="Delete Rehearsal"
        message={toDelete ? `${toDelete.title} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}