import { useMemo, useState } from 'react'
import { Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useDeleteDeliveryZone, useDeliveryZones } from '../../hooks/useStoreDelivery'
import type { StoreDeliveryZoneRow } from '../../types/StoreDelivery.types'
import { toDeliveryZoneQuery } from '../../utils/storeDeliveryUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { DeliveryZoneModal } from './DeliveryZoneModal'

export interface DeliveryZonesTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Delivery feature (125): zones can be added, changed and deleted. */
  canWrite: boolean
  /** The count of presses of the Add Zone button of the page header: the dialog opens when it changes. */
  addRequest: number
}

/**
 * The Delivery Zones (feature 125): the zones of the parish (server-bound, search by the first letters of the name, sorted by name or fee) with their ZIP prefixes, fee, free-above amount and open
 * orders (the amounts have no currency: the zone answer carries none); Add and Edit open a dialog; Delete asks first and is refused while an open delivery order uses the zone (the API says so).
 */
export function DeliveryZonesTab({ pageTitle, canWrite, addRequest }: DeliveryZonesTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editingId, setEditingId] = useState<number>()
  const [toDelete, setToDelete] = useState<StoreDeliveryZoneRow | null>(null)
  const [handledAdd, setHandledAdd] = useState(addRequest)
  const { data, isLoading, isFetching, error } = useDeliveryZones(toDeliveryZoneQuery(state))
  const remove = useDeleteDeliveryZone()
  //#endregion

  //#region Handlers
  const openAdd = () => { setEditingId(undefined); setDialogOpen(true) }

  if (addRequest !== handledAdd) {
    setHandledAdd(addRequest)
    openAdd()
  }
  const close = () => { setDialogOpen(false); setEditingId(undefined) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.zoneId, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreDeliveryZoneRow>[]>(() => [
    { id: 'name', header: 'Zone Name', accessorKey: 'name' },
    { id: 'prefixes', header: 'ZIP Prefixes', accessorKey: 'zipPrefixes', enableSorting: false },
    { id: 'fee', header: 'Delivery Fee', accessorFn: (row) => moneyText(row.fee, null) },
    { id: 'freeAbove', header: 'Free Above', accessorFn: (row) => (row.freeAbove === null ? '-' : moneyText(row.freeAbove, null)), enableSorting: false },
    { id: 'active', header: 'Active', accessorFn: (row) => (row.isActive ? 'Yes' : 'No'), cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Yes' : 'No'}</Badge>, enableSorting: false },
    { id: 'openOrders', header: 'Open Orders', accessorKey: 'openOrders', enableSorting: false },
    { id: 'updated', header: 'Updated', accessorFn: (row) => (row.updatedAt ? formatUtcDateTime(row.updatedAt) : '-'), enableSorting: false },
    actionsColumn<StoreDeliveryZoneRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditDeliveryZone', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditingId(row.zoneId); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteDeliveryZone', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : []), (row) => row.name),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDeliveryZones"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.zoneId)}
        loading={isLoading || isFetching}
        exportFileName="delivery-zones"
        emptyTitle="No Delivery Zones Found"
        emptyDescription="Try a different search, or add the first zone. Members can choose Delivery only in a zone."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <DeliveryZoneModal open={dialogOpen} zoneId={editingId} pageTitle={pageTitle} onClose={close} />
      <ConfirmDialog
        id="dlgDeleteDeliveryZone"
        open={toDelete !== null}
        title="Delete Zone"
        message="Are you sure to delete this Zone? This cannot be undone."
        recordName={toDelete?.name}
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
