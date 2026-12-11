import { useCallback, useMemo, useState } from 'react'
import { Ban, CircleCheck, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useDeleteStoreCategory, useSaveStoreCategory, useStoreCategories } from '../../hooks/useVirtualStore'
import type { StoreCategory } from '../../types/VirtualStore.types'
import { toStoreCategoryFormValues, toStoreCategoryInput } from '../../utils/virtualStoreUtils'
import { StoreCategoryItemsModal } from './StoreCategoryItemsModal'
import { StoreCategoryModal } from './StoreCategoryModal'

const MAX_DIRECT_ACTIONS = 6

export interface StaffCategoriesTabProps {
  pageTitle: string
  canWrite: boolean
  /** The count of presses of the Add Category button of the page header: the dialog opens when it changes. */
  addRequest: number
}

/**
 * The Categories tab of the staff page: the categories of the parish (server-bound, sorted by name or display order) with the Item Count (the total items; a click lists them); Add and Edit open a dialog; a category that holds items, an archived one too, cannot be deleted (the API says so): set In Use to No instead.
 */
export function StaffCategoriesTab({ pageTitle, canWrite, addRequest }: StaffCategoriesTabProps) {
  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, sorting: [{ id: 'name', desc: false }] })
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<StoreCategory>()
  const [toDelete, setToDelete] = useState<StoreCategory | null>(null)
  const [itemsOf, setItemsOf] = useState<StoreCategory | null>(null)
  const [handledAdd, setHandledAdd] = useState(addRequest)
  const { data, isLoading, isFetching, error } = useStoreCategories({
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: emptyToUndefined(state.search),
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  })
  const remove = useDeleteStoreCategory()
  const toggle = useSaveStoreCategory()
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

  /** Change Status: saves the category as it is with In Use flipped (inactive hides the category and its items from the members); it applies at once, as the Items tab does for an item. */
  const changeStatus = useCallback((row: StoreCategory) => {
    const values = { ...toStoreCategoryFormValues(row), isInUse: !row.isInUse }
    toggle.mutate(toStoreCategoryInput(values, row.id), {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [toggle, pageTitle])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreCategory>[]>(() => [
    { id: 'name', header: 'Category Name', accessorKey: 'name' },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'items', header: 'Item Count', accessorFn: (row) => row.totalItems, cell: ({ row }) => <Button id={`btnStoreCategoryItems${String(row.original.id)}`} variant="secondary" size="xs" disabled={row.original.totalItems === 0} onClick={() => { setItemsOf(row.original) }}>{String(row.original.totalItems)}</Button>, enableSorting: false },
    actionsColumn<StoreCategory>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditStoreCategory', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
          row.isInUse
            ? { key: 'deactivate', id: 'menuItemDeactivateStoreCategory', label: 'Change Status', icon: <Icon as={Ban} />, onSelect: () => { changeStatus(row) } }
            : { key: 'activate', id: 'menuItemActivateStoreCategory', label: 'Change Status', icon: <Icon as={CircleCheck} />, onSelect: () => { changeStatus(row) } },
          { key: 'delete', id: 'menuItemDeleteStoreCategory', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: row.totalItems > 0, disabledReason: 'In Use', onSelect: () => { setToDelete(row) } },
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
        id="tblStoreCategories"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="store-categories"
        emptyTitle="No Categories Found"
        emptyDescription="Try a different search, or add the first category."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StoreCategoryItemsModal category={itemsOf} pageTitle={pageTitle} onClose={() => { setItemsOf(null) }} />
      <StoreCategoryModal open={dialogOpen} category={editing} pageTitle={pageTitle} onClose={close} />
      <ConfirmDialog
        id="dlgDeleteStoreCategory"
        open={toDelete !== null}
        title="Delete Category"
        message="Are you sure to delete this Category? This cannot be undone."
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
