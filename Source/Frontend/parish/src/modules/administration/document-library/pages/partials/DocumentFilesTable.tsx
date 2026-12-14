import { useMemo, useState } from 'react'
import { ArrowRightLeft, Eye, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { ConfirmDialog, FileViewerModal, Icon } from '@app/components/ui'
import { formatUtcDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useLibraryDocumentFile, useRemoveDocumentFile } from '../../hooks/useDocumentLibrary'
import type { DocumentFieldMap, LibraryDocumentFile } from '../../types/DocumentLibrary.types'
import { isPdfExtension } from '../../validators/DocumentLibrary.validator'
import { DocumentFieldMapModal } from './DocumentFieldMapModal'

export interface DocumentFilesTableProps {
  documentId: number
  files: LibraryDocumentFile[]
  /** The document is saved as personalised: each PDF offers Map Fields. */
  isPersonalised: boolean
  /** The stored field maps of the document. */
  fieldMaps: readonly DocumentFieldMap[]
  canWrite: boolean
  /** The form is saving: a file cannot be removed meanwhile. */
  busy: boolean
  pageTitle: string
}

/**
 * The stored files of an edited document, one per language: Preview reads the file through the API with the token and shows a PDF or a picture in a dialog (a Word or
 * Excel file offers its download there, under its original name); Remove deletes one language's file at once after a confirmation (the API refuses the last file).
 * Map Fields (a PDF of a saved personalised document) chooses the parishioner detail each fillable field of that PDF is filled with.
 */
export function DocumentFilesTable({ documentId, files, isPersonalised, fieldMaps, canWrite, busy, pageTitle }: DocumentFilesTableProps) {
  //#region Hooks
  const remove = useRemoveDocumentFile()
  //#endregion

  //#region States
  const [viewing, setViewing] = useState<LibraryDocumentFile>()
  const [toRemove, setToRemove] = useState<LibraryDocumentFile | null>(null)
  const [mapping, setMapping] = useState<LibraryDocumentFile | null>(null)
  const file = useLibraryDocumentFile(viewing ? documentId : undefined, viewing?.id)
  //#endregion

  //#region Handlers
  const confirmRemove = () => {
    if (!toRemove) return
    remove.mutate({ documentId, fileId: toRemove.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToRemove(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LibraryDocumentFile>[]>(() => [
    { id: 'language', header: 'Language', accessorKey: 'languageName' },
    { id: 'fileName', header: 'File Name', accessorKey: 'originalFileName' },
    { id: 'size', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes), enableSorting: false, meta: { align: 'right' } },
    { id: 'uploadedOn', header: 'Uploaded On', accessorFn: (row) => formatUtcDate(row.createdAt), enableSorting: false },
    actionsColumn<LibraryDocumentFile>((row) => [
      { key: 'preview', id: 'menuItemPreviewDocumentFile', label: 'Preview', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
      ...(canWrite && isPersonalised && isPdfExtension(row.fileExtension)
        ? [{ key: 'mapFields', id: 'menuItemMapFields', label: 'Map Fields', icon: <Icon as={ArrowRightLeft} />, disabled: busy, onSelect: () => { setMapping(row) } }]
        : []),
      ...(canWrite
        ? [{ key: 'remove', id: 'menuItemRemoveDocumentFile', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: busy, onSelect: () => { setToRemove(row) } }]
        : []),
    ]),
  ], [canWrite, busy, isPersonalised])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        id="tblDocumentFiles"
        columns={columns}
        data={files}
        getRowId={(row) => String(row.id)}
        level="secondary"
        searchable={false}
        columnMenu={false}
        hidePrint
        emptyTitle="No Files Found"
      />
      <FileViewerModal
        id="dlgPreviewDocumentFile"
        open={viewing !== undefined}
        title={viewing?.originalFileName ?? ''}
        file={file.data}
        loading={file.isLoading}
        error={file.error ? errorMessage(file.error) : undefined}
        onClose={() => { setViewing(undefined) }}
        onDownload={viewing && file.data ? () => { saveFile(file.data, viewing.originalFileName) } : undefined}
      />
      <ConfirmDialog
        id="dlgRemoveDocumentFile"
        open={toRemove !== null}
        title="Remove File"
        message="Are you sure to delete this File? This cannot be undone."
        recordName={toRemove ? `${toRemove.languageName}: ${toRemove.originalFileName}` : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
      {mapping && <DocumentFieldMapModal documentId={documentId} file={mapping} fieldMaps={fieldMaps} pageTitle={pageTitle} onClose={() => { setMapping(null) }} />}
    </>
  )
  //#endregion
}
