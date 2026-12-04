import { useMemo, useState } from 'react'
import { Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useDeleteStoreCategory, useStoreCategories } from '../../hooks/useVirtualStore'
import type { StoreCategory } from '../../types/VirtualStore.types'
import { StoreCategoryItemsModal } from './StoreCategoryItemsModal'
import { StoreCategoryModal } from './StoreCategoryModal'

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
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, sorting: [{ id: 'order', desc: false }] })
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
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreCategory>[]>(() => [
    { id: 'name', header: 'Category Name', accessorKey: 'name' },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'order', header: 'Display Order', accessorFn: (row) => (row.displayOrder === null ? '-' : String(row.displayOrder)) },
    { id: 'inUse', header: 'In Use', accessorFn: (row) => (row.isInUse ? 'Yes' : 'No'), cell: ({ row }) => <Badge tone={row.original.isInUse ? 'success' : 'neutral'}>{row.original.isInUse ? 'Yes' : 'No'}</Badge>, enableSorting: false },
    { id: 'items', header: 'Item Count', accessorFn: (row) => row.totalItems, cell: ({ row }) => <Button id={`btnStoreCategoryItems${String(row.original.id)}`} variant="ghost" size="sm" disabled={row.original.totalItems === 0} onClick={() => { setItemsOf(row.original) }}>{String(row.original.totalItems)}</Button>, enableSorting: false },
    actionsColumn<StoreCategory>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditStoreCategory', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteStoreCategory', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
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
