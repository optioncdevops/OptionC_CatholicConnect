import { useMemo, useState } from 'react'
import { Eye, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { useDataRequestCategories, useDeleteCategory } from '../../hooks/useDataRequests'
import type { DataRequestCategory } from '../../types/DataRequest.types'
import { DATA_REQUEST_PATHS, DATA_REQUEST_TITLE, acceptedText } from '../../utils/dataRequestUtils'
import { CategoryViewModal } from './CategoryViewModal'

interface CategoriesTabProps {
  /** Whether the user may change data requests (Read/Write on the menu feature). */
  canWrite: boolean
}

/**
 * The data request categories (legacy "Category View"): the diocese's own and the global one, with their active requests. The legacy API sends
 * the whole list (client-mode table). View shows the description; a writer can add a request to a category or delete one of the diocese's own
 * categories (asked first; its requests stay). Editing a category is not offered: the legacy API has no update and its category read is broken.
 */
export function CategoriesTab({ canWrite }: CategoriesTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useDataRequestCategories()
  const remove = useDeleteCategory()
  //#endregion

  //#region States
  const [viewed, setViewed] = useState<DataRequestCategory | null>(null)
  const [toDelete, setToDelete] = useState<DataRequestCategory | null>(null)
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(DATA_REQUEST_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(DATA_REQUEST_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DataRequestCategory>[]>(() => [
    { id: 'name', header: 'Category Name', accessorKey: 'name' },
    { id: 'activeRequests', header: 'Active Requests', accessorKey: 'activeRequests', meta: { align: 'right' } },
    { id: 'submissions', header: 'Accepted Submissions', accessorFn: (category) => acceptedText(category), enableSorting: false },
    { id: 'isOwn', header: 'Scope', accessorFn: (category) => (category.isOwn ? 'Diocese' : 'Global') },
    actionsColumn<DataRequestCategory>((category) => [
      { key: 'view', id: 'menuItemViewCategory', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewed(category) } },
      ...(canWrite
        ? [{ key: 'addRequest', id: 'menuItemAddCategoryRequest', label: 'Add Data Request', icon: <Icon as={Plus} />, onSelect: () => { void navigate(DATA_REQUEST_PATHS.add, { state: { categoryId: category.id } }) } }]
        : []),
      ...(canWrite && category.isOwn
        ? [{ key: 'delete', id: 'menuItemDeleteCategory', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(category) } }]
        : []),
    ]),
  ], [navigate, canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={DATA_REQUEST_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDataRequestCategories"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by category..."
        exportFileName="data-request-categories"
        onRowClick={(row) => { setViewed(row) }}
        emptyTitle="No Categories Found"
        emptyDescription="Add a category to group the data requests."
      />
      <CategoryViewModal category={viewed} onClose={() => { setViewed(null) }} />
      <ConfirmDialog
        id="dlgDeleteCategory"
        open={toDelete !== null}
        title="Delete Category"
        message={`Are you sure you want to delete ${toDelete?.name ?? 'this category'}? Its data requests stay in the request list.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
