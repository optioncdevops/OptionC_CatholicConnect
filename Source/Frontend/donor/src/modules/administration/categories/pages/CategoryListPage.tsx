import { useMemo, useState } from 'react'
import { Ban, CircleCheck, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText } from '@app/utilities/valueConvert'
import { useCategoryList, useChangeCategoryStatus, useDeleteCategory } from '../hooks/useCategories'
import type { Category, CategoryListQuery } from '../types/Category.types'
import { CATEGORY_PATHS, canChangeCategory, categoryStatusLabel, categoryStatusTone, toPageQuery, toStatusInput } from '../utils/categoryUtils'
import { CategoryFormModal } from './partials/CategoryFormModal'

const PAGE_TITLE = 'Charitable Donation'

/** The category dialog: closed, or open for an add (`category` null) or an edit. */
interface DialogState {
  open: boolean
  category: Category | null
}

/** The status change waiting for its confirmation: the row and whether it becomes Active. */
interface StatusChange {
  category: Category
  isActive: boolean
}

/**
 * Charitable Donation (`/charitable-organization-donation`, Admin; legacy category grid): the donation categories of the
 * organisation and the global "General", paged, searched (name) and sorted by name on the server, each with its Status (Active or Inactive,
 * owner reviews 2026-12-01 and 2026-12-02). Add and Edit open a dialog; Activate, Deactivate and Delete ask first. Every row of the organisation,
 * Active or Inactive, has Edit, Activate or Deactivate, and Delete; the global row has no action. A deleted category leaves the list.
 */
export default function CategoryListPage() {
  //#region Hooks
  const access = useFeatureAccess(CATEGORY_PATHS.list)
  const changeStatus = useChangeCategoryStatus()
  const deleteCategory = useDeleteCategory()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [dialog, setDialog] = useState<DialogState>({ open: false, category: null })
  const [toChange, setToChange] = useState<StatusChange | null>(null)
  const [toDelete, setToDelete] = useState<Category | null>(null)
  const query: CategoryListQuery = toPageQuery(state)
  const { data, isLoading, isFetching, error } = useCategoryList(query)
  //#endregion

  //#region Handlers
  const handleAdd = () => { setDialog({ open: true, category: null }) }

  const confirmStatus = () => {
    if (!toChange) return
    changeStatus.mutate(toStatusInput(toChange.category, toChange.isActive), {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToChange(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToChange(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    deleteCategory.mutate(toDelete.categoryId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Category>[]>(() => [
    { id: 'name', header: 'Category Name', accessorFn: (row) => row.categoryName },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => categoryStatusLabel(row),
      cell: ({ row }) => <Badge tone={categoryStatusTone(row.original)}>{categoryStatusLabel(row.original)}</Badge>,
    },
    ...(access.canWrite
      ? [actionsColumn<Category>((row) => {
          const items: RowActionItem[] = []
          if (!canChangeCategory(row)) return items
          items.push({ key: 'edit', id: 'menuItemEditCategory', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ open: true, category: row }) } })
          // Edit, Delete, then the other actions (owner order 2026-12-07).
          items.push({ key: 'delete', id: 'menuItemDeleteCategory', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } })
          // The icon shows the row's status (Active: a check, Inactive: a ban sign; owner request 2026-12-04); the label and tooltip name the action.
          items.push(row.isActive
            ? { key: 'deactivate', id: 'menuItemDeactivateCategory', label: 'Deactivate', icon: <Icon as={CircleCheck} />, onSelect: () => { setToChange({ category: row, isActive: false }) } }
            : { key: 'activate', id: 'menuItemActivateCategory', label: 'Activate', icon: <Icon as={Ban} />, onSelect: () => { setToChange({ category: row, isActive: true }) } })
          return items
        })]
      : []),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddCategory" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add Category</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCategories"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.categoryId)}
        loading={isLoading || isFetching}
        emptyTitle="No Categories Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first category.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <CategoryFormModal open={dialog.open} category={dialog.category} pageTitle={PAGE_TITLE} onClose={() => { setDialog({ open: false, category: null }) }} />
      <ConfirmDialog
        id="dlgChangeCategoryStatus"
        open={toChange !== null}
        title={toChange?.isActive ? 'Activate Category' : 'Deactivate Category'}
        message={toChange?.isActive ? 'Are you sure to activate this Category?' : 'Are you sure to deactivate this Category?'}
        recordName={toChange?.category.categoryName}
        confirmLabel={toChange?.isActive ? 'Activate' : 'Deactivate'}
        tone={toChange?.isActive ? 'success' : 'warning'}
        loading={changeStatus.isPending}
        onConfirm={confirmStatus}
        onCancel={() => { setToChange(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteCategory"
        open={toDelete !== null}
        title="Delete Category"
        message="Are you sure to delete this Category? This cannot be undone."
        recordName={toDelete?.categoryName}
        confirmLabel="Delete"
        tone="danger"
        loading={deleteCategory.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
