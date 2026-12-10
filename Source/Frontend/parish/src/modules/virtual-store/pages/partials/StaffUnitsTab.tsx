import { useCallback, useMemo, useState } from 'react'
import { Ban, CircleCheck, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useDeleteStoreUnit, useSaveStoreUnit, useStoreUnits } from '../../hooks/useVirtualStore'
import type { StoreUnit } from '../../types/VirtualStore.types'
import { toStoreUnitFormValues, toStoreUnitInput } from '../../utils/virtualStoreUtils'
import { StoreUnitModal } from './StoreUnitModal'

const MAX_DIRECT_ACTIONS = 6

export interface StaffUnitsTabProps {
  pageTitle: string
  canWrite: boolean
  /** The count of presses of the Add Unit button of the page header: the dialog opens when it changes. */
  addRequest: number
}

/**
 * The Unit tab of the Master page: the item units of the parish (server-bound, sorted by name, item count or status; the system units are listed too and are read only) with the Item Count; Add and Edit open a dialog; a unit that items use cannot be deleted (the API says so): set it Inactive instead.
 */
export function StaffUnitsTab({ pageTitle, canWrite, addRequest }: StaffUnitsTabProps) {
  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, sorting: [{ id: 'name', desc: false }] })
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<StoreUnit>()
  const [toDelete, setToDelete] = useState<StoreUnit | null>(null)
  const [handledAdd, setHandledAdd] = useState(addRequest)
  const { data, isLoading, isFetching, error } = useStoreUnits({
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: emptyToUndefined(state.search),
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  })
  const remove = useDeleteStoreUnit()
  const toggle = useSaveStoreUnit()
  //#endregion

  //#region Handlers
  const openAdd = () => { setEditing(undefined); setDialogOpen(true) }

  if (addRequest !== handledAdd) {
    setHandledAdd(addRequest)
    openAdd()
  }
  const close = () => { setDialogOpen(false); setEditing(undefined) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }

  /** Change Status: saves the unit as it is with Active flipped (an inactive unit is no longer offered on the item form); it applies at once. */
  const changeStatus = useCallback((row: StoreUnit) => {
    const values = { ...toStoreUnitFormValues(row), isActive: !row.isActive }
    toggle.mutate(toStoreUnitInput(values, row.id), {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [toggle, pageTitle])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreUnit>[]>(() => [
    { id: 'name', header: 'Unit Name', accessorKey: 'name' },
    actionsColumn<StoreUnit>((row) => (canWrite && !row.isSystem
      ? [
          { key: 'edit', id: 'menuItemEditStoreUnit', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
          row.isActive
            ? { key: 'deactivate', id: 'menuItemDeactivateStoreUnit', label: 'Change Status', icon: <Icon as={Ban} />, onSelect: () => { changeStatus(row) } }
            : { key: 'activate', id: 'menuItemActivateStoreUnit', label: 'Change Status', icon: <Icon as={CircleCheck} />, onSelect: () => { changeStatus(row) } },
          { key: 'delete', id: 'menuItemDeleteStoreUnit', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: row.itemCount > 0, disabledReason: 'In Use', onSelect: () => { setToDelete(row) } },
        ]
      : []), (row) => row.name, MAX_DIRECT_ACTIONS),
  ], [canWrite, changeStatus])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblStoreUnits"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="store-units"
        emptyTitle="No Units Found"
        emptyDescription="Try a different search, or add the first unit."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StoreUnitModal open={dialogOpen} unit={editing} pageTitle={pageTitle} onClose={close} />
      <ConfirmDialog
        id="dlgDeleteStoreUnit"
        open={toDelete !== null}
        title="Delete Unit"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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
