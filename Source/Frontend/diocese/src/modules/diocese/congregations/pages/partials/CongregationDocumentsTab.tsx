import { useCallback, useMemo, useState } from 'react'
import { Download, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { formatFileSize } from '@app/utilities/fileSize'
import { useCongregationDocumentTypes, useCongregationDocuments, useDeleteCongregationDocument, useDownloadCongregationDocument } from '../../hooks/useCongregationDetails'
import type { CongregationDetailTabProps, CongregationDocument } from '../../types/Congregation.types'
import { congregationRecordPath, toDocumentQuery, toLookupOptions, toRecordState } from '../../utils/congregationUtils'

/** The Documents tab: the agreements, consents, decrees and other files of the congregation in the diocese, paged on the server, with a Type filter, Upload (the Upload Document page), Download and Delete. */
export function CongregationDocumentsTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteCongregationDocument(kind)
  const types = useCongregationDocumentTypes(kind)
  const { mutate: downloadFile, isPending: isDownloading } = useDownloadCongregationDocument(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [documentTypeId, setDocumentTypeId] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<CongregationDocument | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationDocuments(kind, toDocumentQuery(presence.id, state, documentTypeId))
  //#endregion

  //#region Handlers
  const handleTypeChange = (value: string | null) => {
    setDocumentTypeId(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleDownload = useCallback((row: CongregationDocument) => {
    downloadFile(row.id, {
      onSuccess: (file) => { downloadBlob(file, row.originalFileName) },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }, [downloadFile, kind.title])

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(kind.title, result); setToDelete(null) },
      onError: (e) => { notify.failure(kind.title, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationDocument>[]>(() => [
    { id: 'type', header: 'Type', accessorKey: 'documentTypeName' },
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'house', header: 'House', accessorFn: (row) => row.houseName ?? '-', enableSorting: false },
    { id: 'documentDate', header: 'Date', accessorFn: (row) => formatDate(row.documentDate) },
    { id: 'validTo', header: 'Valid To', accessorFn: (row) => formatDate(row.validTo) },
    { id: 'size', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes), enableSorting: false, meta: { align: 'right' } },
    actionsColumn<CongregationDocument>((row) => [
      { key: 'download', id: `menuItemDownload${kind.label}Document`, label: 'Download', icon: <Icon as={Download} />, onSelect: () => { handleDownload(row) } },
      ...(canWrite ? [{ key: 'delete', id: `menuItemDelete${kind.label}Document`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
    ]),
  ], [canWrite, handleDownload, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}DocumentType`} label="Type" placeholder="All" clearable searchable={false} options={toLookupOptions(types.data ?? [])} value={documentTypeId} onChange={handleTypeChange} />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnUpload${kind.label}Document`} startIcon={<Icon as={Upload} />} onClick={() => { void navigate(congregationRecordPath(kind, 'document', 'add'), { state: toRecordState(presence.id) }) }}>Upload Document</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Documents`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching || isDownloading}
        exportFileName={`${kind.exportFileName}-documents`}
        emptyTitle="No Documents Found"
        emptyDescription={canWrite ? 'Try a different search, or upload the first document.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id={`dlgDelete${kind.label}Document`}
        open={toDelete !== null}
        title="Delete Document"
        message="Are you sure to delete this Document? This cannot be undone."
        recordName={toDelete?.title}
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
