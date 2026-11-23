import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useDeleteWorshipItem, useWorshipItems } from '../../hooks/useWorshipPlanner'
import type { WorshipItemRow } from '../../types/WorshipPlanner.types'
import { itemStatusLabel } from '../../utils/worshipPlannerUtils'
import { ServiceItemDialog } from './ServiceItemDialog'

export interface ServiceItemsCardProps {
  serviceId: number
  canWrite: boolean
  pageTitle: string
}

/** The Schedules tab of a service (legacy `element/:serviceId`): the schedule items by order number, each with a team of the service, songs and a status. */
export function ServiceItemsCard({ serviceId, canWrite, pageTitle }: ServiceItemsCardProps) {
  //#region Hooks
  const items = useWorshipItems(serviceId)
  const remove = useDeleteWorshipItem()
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editId, setEditId] = useState<number>()
  const [toDelete, setToDelete] = useState<WorshipItemRow | null>(null)
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditId(undefined) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<WorshipItemRow>[]>(() => [
    { id: 'orderNo', header: 'Order No', accessorKey: 'orderNo' },
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'duration', header: 'Duration', accessorKey: 'duration', enableSorting: false },
    { id: 'team', header: 'Team', accessorKey: 'teamName' },
    { id: 'songs', header: 'Songs', accessorFn: (row) => row.songs ?? '-', enableSorting: false },
    { id: 'ledBy', header: 'Led By', accessorKey: 'ledBy' },
    { id: 'status', header: 'Status', accessorFn: (row) => itemStatusLabel(row.statusId) },
    actionsColumn<WorshipItemRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditWorshipItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditId(row.id); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteWorshipItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  const rows = items.data ?? []
  const nextOrderNo = rows.reduce((max, row) => Math.max(max, row.orderNo), 0) + 1
  return (
    <Stack gap={4}>
      <Show when={items.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(items.error)}</Alert>
      </Show>
      <SecondaryCard title="Schedules" actions={canWrite ? <Button size="sm" id="btnAddWorshipItem" startIcon={<Icon as={Plus} />} onClick={() => { setEditId(undefined); setDialogOpen(true) }}>Add Schedule</Button> : undefined}>
        <DataTable
          level="tertiary"
          id="tblWorshipItems"
          columns={columns}
          data={rows}
          getRowId={(row) => String(row.id)}
          loading={items.isLoading || items.isFetching}
          searchPlaceholder="Search the schedule"
          exportFileName="schedules"
          emptyTitle="No Schedule Items Found"
          emptyDescription={canWrite ? 'Add a team first, then the items of the service.' : 'No items are recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <ServiceItemDialog serviceId={serviceId} itemId={editId} nextOrderNo={nextOrderNo} pageTitle={pageTitle} onClose={close} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteWorshipItem"
        open={toDelete !== null}
        title="Delete Schedule Item"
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