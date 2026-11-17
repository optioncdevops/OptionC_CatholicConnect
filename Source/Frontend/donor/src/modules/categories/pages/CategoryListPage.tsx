import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Switch } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText } from '@app/utilities/valueConvert'
import { useCategoryList, useDeleteCategory } from '../hooks/useCategories'
import type { Category, CategoryListQuery } from '../types/Category.types'
import { CATEGORY_PATHS, canChangeCategory, categoryDisplayName, toPageQuery } from '../utils/categoryUtils'
import { CategoryFormModal } from './partials/CategoryFormModal'

const PAGE_TITLE = 'Charitable Organization Donation'

/** The category dialog: closed, or open for an add (`category` null) or an edit. */
interface DialogState {
  open: boolean
  category: Category | null
}

/**
 * Charitable Organization Donation (`/charitable-organization-donation`, Admin; legacy category grid): the donation categories of the
 * organisation and the global "General", paged, searched (name) and sorted by name on the server; Include Deleted Category also lists the
 * deleted rows (marked " *"). Add and Edit open a dialog; Delete asks first. The global row and the deleted rows have no Edit or Delete.
 */
export default function CategoryListPage() {
  //#region Hooks
  const access = useFeatureAccess(CATEGORY_PATHS.list)
  const remove = useDeleteCategory()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [includeDeleted, setIncludeDeleted] = useState(false)
  const [dialog, setDialog] = useState<DialogState>({ open: false, category: null })
  const [toDelete, setToDelete] = useState<Category | null>(null)
  const query: CategoryListQuery = { ...toPageQuery(state), includeDeleted }
  const { data, isLoading, isFetching, error } = useCategoryList(query)
  //#endregion

  //#region Handlers
  const handleAdd = () => { setDialog({ open: true, category: null }) }

  const handleIncludeDeleted = (checked: boolean) => {
    setIncludeDeleted(checked)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.categoryId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage && !includeDeleted) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Category>[]>(() => [
    { id: 'name', header: 'Category Name', accessorFn: (row) => categoryDisplayName(row) },
    ...(access.canWrite
      ? [actionsColumn<Category>((row) => (canChangeCategory(row)
          ? [
              { key: 'edit', id: 'menuItemEditCategory', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ open: true, category: row }) } },
              { key: 'delete', id: 'menuItemDeleteCategory', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
            ]
          : []))]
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
      <FilterBar>
        <Switch id="chkIncludeDeletedCategory" label="Include Deleted Category" checked={includeDeleted} onChange={handleIncludeDeleted} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCategories"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.categoryId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by category name..."
        emptyTitle="No Categories Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first category.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <CategoryFormModal open={dialog.open} category={dialog.category} pageTitle={PAGE_TITLE} onClose={() => { setDialog({ open: false, category: null }) }} />
      <ConfirmDialog
        id="dlgDeleteCategory"
        open={toDelete !== null}
        title="Delete Category"
        message="Are You Sure To Delete This Category?"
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
