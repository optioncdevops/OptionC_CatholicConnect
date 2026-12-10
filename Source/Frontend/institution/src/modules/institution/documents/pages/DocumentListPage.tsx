import { useCallback, useMemo, useState } from 'react'
import { Download, Pencil, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { formatFileSize } from '@app/utilities/fileSize'
import { useDeleteDocument, useDocumentList, useDocumentTypes, useDownloadDocument } from '../hooks/useDocuments'
import type { InstitutionDocumentRow } from '../types/Document.types'
import { DOCUMENT_PATHS, toDocumentQuery, toTypeOptions } from '../utils/documentUtils'

const PAGE_TITLE = 'Documents'

/**
 * Documents (feature 4, `InstitutionDocument/*`): the institution's charters, recognition decrees, agreements, licences and certificates, bound on the server (rule F-14)
 * with a Type filter. Upload Document and Edit open the form page; Download fetches the file through the authorized API; Delete asks first and removes the file too.
 * Manage access shows Upload, Edit and Delete; View access only the list and Download.
 */
export default function DocumentListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.documents)
  const types = useDocumentTypes()
  const remove = useDeleteDocument()
  const { mutate: downloadFile, isPending: isDownloading } = useDownloadDocument()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [documentTypeId, setDocumentTypeId] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<InstitutionDocumentRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useDocumentList(toDocumentQuery(state, documentTypeId))
  const typeOptions = useMemo(() => toTypeOptions(types.data ?? []), [types.data])
  //#endregion

  //#region Handlers
  const handleTypeChange = (value: string | null) => {
    setDocumentTypeId(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleDownload = useCallback((row: InstitutionDocumentRow) => {
    downloadFile(row.id, {
      onSuccess: (file) => { downloadBlob(file, row.originalFileName) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [downloadFile])

  const handleEdit = useCallback((row: InstitutionDocumentRow) => { void navigate(DOCUMENT_PATHS.edit, { state: { id: row.id } }) }, [navigate])

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionDocumentRow>[]>(() => [
    { id: 'type', header: 'Type', accessorKey: 'documentTypeName' },
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'documentDate', header: 'Issued On', accessorFn: (row) => formatDate(row.documentDate) },
    { id: 'validTo', header: 'Expires On', accessorFn: (row) => formatDate(row.validTo) },
    { id: 'fileName', header: 'File', accessorKey: 'originalFileName', enableSorting: false },
    { id: 'size', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes), enableSorting: false, meta: { align: 'right' } },
    { id: 'uploadedBy', header: 'Uploaded By', accessorFn: (row) => row.uploadedByName ?? '-', enableSorting: false },
    { id: 'uploadedAt', header: 'Uploaded At', accessorFn: (row) => formatDateTime(row.uploadedAt) },
    actionsColumn<InstitutionDocumentRow>((row) => [
      { key: 'download', id: 'menuItemDownloadDocument', label: 'Download', icon: <Icon as={Download} />, onSelect: () => { handleDownload(row) } },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditDocument', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { handleEdit(row) } },
            { key: 'delete', id: 'menuItemDeleteDocument', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [access.canWrite, handleDownload, handleEdit])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnUploadDocument" startIcon={<Icon as={Upload} />} onClick={() => { void navigate(DOCUMENT_PATHS.add) }}>Upload Document</Button>
          </Show>
        }
      />
      <FilterBar>
        <Select id="filterDocumentType" label="Type" placeholder="All" clearable searchable={false} loading={types.isLoading} options={typeOptions} value={documentTypeId} onChange={handleTypeChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDocuments"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching || isDownloading}
        exportFileName="documents"
        emptyTitle="No Documents Found"
        emptyDescription={access.canWrite ? 'Try a different search, or upload the first document.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteDocument"
        open={toDelete !== null}
        title="Delete Document"
        message="Are you sure to delete this document? This cannot be undone."
        recordName={toDelete?.title}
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
