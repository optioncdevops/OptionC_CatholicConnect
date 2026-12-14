import { useMemo, useState } from 'react'
import { ArrowLeft, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteDocumentCategory, useDocumentCategories } from '../hooks/useDocumentLibrary'
import type { DocumentCategoryRow } from '../types/DocumentLibrary.types'
import { CATEGORY_STATUS_OPTIONS, toDocumentCategoryQuery } from '../utils/documentLibraryUtils'
import { DocumentCategoryModal } from './partials/DocumentCategoryModal'

const PAGE_TITLE = 'Document Categories'

/** The dialog state: closed, an add (no id) or an edit. */
type CategoryDialog = { open: false } | { open: true; id?: number }

/**
 * Document Categories (`/document-categories`, reached from the Document Library): the parish's categories, paged, sorted and searched on the server, with a Status
 * filter. Add and Edit open a dialog (four fields, rule F-21); Delete asks first and the API refuses a category that still has documents (deactivate it instead).
 */
export default function DocumentCategoryListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/document-library')
  const remove = useDeleteDocumentCategory()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [isActive, setIsActive] = useState('')
  const [dialog, setDialog] = useState<CategoryDialog>({ open: false })
  const [toDelete, setToDelete] = useState<DocumentCategoryRow | null>(null)
  const { data, isLoading, isFetching, error } = useDocumentCategories(toDocumentCategoryQuery(isActive, state))
  //#endregion

  //#region Handlers
  const changeStatus = (value: string | null) => {
    setIsActive(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DocumentCategoryRow>[]>(() => [
    { id: 'name', header: 'Category Name', accessorKey: 'name' },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'sortOrder', header: 'Display Order', accessorFn: (row) => intToText(row.sortOrder), meta: { align: 'right' } },
    { id: 'documents', header: 'Documents', accessorFn: (row) => intToText(row.documentCount), meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    actionsColumn<DocumentCategoryRow>((row) => (access.canWrite
      ? [
          { key: 'edit', id: 'menuItemEditDocumentCategory', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ open: true, id: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteDocumentCategory', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnBackToDocumentLibrary" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/document-library') }}>Back</Button>
            <Show when={access.canWrite}>
              <Button id="btnAddDocumentCategory" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ open: true }) }}>Add Category</Button>
            </Show>
          </Row>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterCategoryStatus" label="Status" placeholder="All" value={isActive} onChange={changeStatus} options={CATEGORY_STATUS_OPTIONS} searchable={false} />
      </FilterBar>
      <DataTable
        id="tblDocumentCategories"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={access.canWrite ? (row) => { setDialog({ open: true, id: row.id }) } : undefined}
        loading={isLoading || isFetching}
        exportFileName="document-categories"
        emptyTitle="No Categories Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first category.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <DocumentCategoryModal
        open={dialog.open}
        categoryId={dialog.open ? dialog.id : undefined}
        pageTitle={PAGE_TITLE}
        onClose={() => { setDialog({ open: false }) }}
      />
      <ConfirmDialog
        id="dlgDeleteDocumentCategory"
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
