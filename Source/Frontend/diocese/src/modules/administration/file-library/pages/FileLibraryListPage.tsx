import { useMemo, useState } from 'react'
import { Download, Eye, History, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { FilePreviewModal } from '../components/FilePreviewModal'
import { useDeleteLibraryFile, useDownloadLibraryFile, useFileLibraryList } from '../hooks/useFileLibrary'
import type { LibraryFile } from '../types/FileLibrary.types'
import { FILE_LIBRARY_PATHS, FILE_LIBRARY_TITLE, filterLibraryFiles, toAudienceFilterOptions } from '../utils/fileLibraryUtils'
import { FILE_LIBRARY_AVAILABLE_OPTIONS, isPreviewableImage } from '../validators/FileLibrary.validator'
import { FileAccessLogModal } from './partials/FileAccessLogModal'

/**
 * The diocese's File Library in the legacy school system (legacy `/file-library-list`; menu feature 54): the files the diocese shares with
 * its schools, newest first. The legacy API cannot page, so the whole list comes at once and the table pages, sorts and searches in the
 * browser (client mode), filtered there by Available and Target Audience. Preview and the access log are open to every reader; add, edit and delete need Read/Write, which the Diocese API
 * checks again (the legacy API checks no right).
 */
export default function FileLibraryListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(FILE_LIBRARY_PATHS.list)
  const { data, isLoading, isFetching, error } = useFileLibraryList()
  const remove = useDeleteLibraryFile()
  const { mutate: downloadFile } = useDownloadLibraryFile()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<LibraryFile | null>(null)
  const [toPreview, setToPreview] = useState<LibraryFile | null>(null)
  const [logFile, setLogFile] = useState<LibraryFile | null>(null)
  const [available, setAvailable] = useState('')
  const [audience, setAudience] = useState('')
  //#endregion

  //#region Functions
  const files = useMemo(() => filterLibraryFiles(data ?? [], available, audience), [data, available, audience])
  const audienceOptions = useMemo(() => toAudienceFilterOptions(data ?? []), [data])
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(FILE_LIBRARY_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(FILE_LIBRARY_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LibraryFile>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'description', header: 'Description', accessorKey: 'description' },
    { id: 'targetSchools', header: 'Target Schools', accessorKey: 'targetSchools' },
    { id: 'targetAudience', header: 'Target Audience', accessorKey: 'targetAudience' },
    { id: 'addedDate', header: 'Date Added', accessorKey: 'addedDate', cell: ({ row }) => formatDate(row.original.addedDate) },
    { id: 'startDate', header: 'Start Date', accessorKey: 'startDate', cell: ({ row }) => formatDate(row.original.startDate) },
    { id: 'endDate', header: 'End Date', accessorKey: 'endDate', cell: ({ row }) => formatDate(row.original.endDate) },
    { id: 'isAvailable', header: 'Available', accessorFn: (file) => (file.isAvailable ? 'Yes' : 'No') },
    actionsColumn<LibraryFile>((file) => [
      // An image opens in the preview dialog; any other file (PDF, Word, Excel) is saved at once, since the app cannot show it.
      isPreviewableImage(file.fileName)
        ? { key: 'preview', id: 'menuItemPreviewFile', label: 'Preview', icon: <Icon as={Eye} />, onSelect: () => { setToPreview(file) } }
        : { key: 'download', id: 'menuItemDownloadFile', label: 'Download', icon: <Icon as={Download} />, onSelect: () => { downloadFile(file.fileName, { onSuccess: (blob) => { downloadBlob(blob, file.fileName) }, onError: (e) => { notify.failure(FILE_LIBRARY_TITLE, e) } }) } },
      { key: 'log', id: 'menuItemFileAccessLog', label: 'Access Log', icon: <Icon as={History} />, onSelect: () => { setLogFile(file) } },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditFile', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(FILE_LIBRARY_PATHS.edit, { state: { id: file.id } }) } },
            { key: 'delete', id: 'menuItemDeleteFile', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(file) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite, downloadFile])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={FILE_LIBRARY_TITLE}
        actions={access.canWrite ? <Button id="btnAddFile" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(FILE_LIBRARY_PATHS.add) }}>Add File</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={FILE_LIBRARY_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterFileAvailable" label="Available" placeholder="Select available" searchable={false} options={FILE_LIBRARY_AVAILABLE_OPTIONS} value={available || null} onChange={(value) => { setAvailable(value ?? '') }} />
        <Select id="filterFileTargetAudience" label="Target Audience" placeholder="Select target audience" searchable={false} options={audienceOptions} value={audience || null} onChange={(value) => { setAudience(value ?? '') }} />
      </FilterBar>
      <DataTable
        id="tblFileLibrary"
        columns={columns}
        data={files}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="file-library"
        onRowClick={access.canWrite ? (row) => { void navigate(FILE_LIBRARY_PATHS.edit, { state: { id: row.id } }) } : undefined}
        emptyTitle="No Files Found"
        emptyDescription={access.canWrite ? 'Add the first file of the library.' : 'The diocese has no file in the library.'}
      />
      <FilePreviewModal file={toPreview} pageTitle={FILE_LIBRARY_TITLE} onClose={() => { setToPreview(null) }} />
      <FileAccessLogModal file={logFile} pageTitle={FILE_LIBRARY_TITLE} onClose={() => { setLogFile(null) }} />
      <ConfirmDialog
        id="dlgDeleteFile"
        open={toDelete !== null}
        title="Delete File"
        message="Are you sure to delete this File? This cannot be undone."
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
