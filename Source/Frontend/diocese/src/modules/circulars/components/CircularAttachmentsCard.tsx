import { useCallback, useMemo, useState } from 'react'
import { FileDown, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useCircularAttachmentDownload, useRemoveCircularAttachment, useUploadCircularAttachment } from '../hooks/useCircular'
import type { CircularFile } from '../types/Circular.types'
import { CIRCULAR_FILE_KIND, CIRCULAR_FILE_LIMITS, validateCircularFiles } from '../validators/Circular.validator'

export interface CircularAttachmentsCardProps {
  circularId: number
  /** The stored attachments (kind 1), in their order. */
  attachments: CircularFile[]
  canWrite: boolean
  pageTitle: string
}

/**
 * The attachments of a circular: PDF, PNG or JPEG files of at most 10 MB, at most 10, downloaded through the API with the token (never a bare URL) and saved under their
 * original name; a writer sends new ones one by one and removes one after a confirmation. Read only on the view page.
 */
export function CircularAttachmentsCard({ circularId, attachments, canWrite, pageTitle }: CircularAttachmentsCardProps) {
  //#region Hooks
  const { mutate: readFile } = useCircularAttachmentDownload()
  const upload = useUploadCircularAttachment()
  const remove = useRemoveCircularAttachment()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<CircularFile | null>(null)
  //#endregion

  //#region Functions
  const room = CIRCULAR_FILE_LIMITS.attachment.maxCount - attachments.length
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateCircularFiles(attachments, next, CIRCULAR_FILE_KIND.attachment)
    if (check.message) notify.warning(pageTitle, check.message)
    setFiles(check.accepted)
  }

  const uploadAll = async () => {
    for (const file of files) {
      try {
        notify.result(pageTitle, await upload.mutateAsync({ circularId, file }))
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(pageTitle, e)
        return
      }
    }
  }

  const download = useCallback((attachment: CircularFile) => {
    readFile({ circularId, fileId: attachment.id }, {
      onSuccess: (file) => { saveFile(file, attachment.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [circularId, readFile, pageTitle])

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ circularId, fileId: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CircularFile>[]>(() => [
    { id: 'originalName', header: 'File Name', accessorKey: 'originalName', enableSorting: false },
    { id: 'sizeBytes', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes), enableSorting: false },
    actionsColumn<CircularFile>((row) => [
      { key: 'download', id: 'menuItemDownloadCircularAttachment', label: 'Download', icon: <Icon as={FileDown} />, onSelect: () => { download(row) } },
      ...(canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteCircularAttachment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ], (row) => row.originalName),
  ], [canWrite, download])
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionCircularAttachments" title="Attachments" description={canWrite ? `Up to ${String(CIRCULAR_FILE_LIMITS.attachment.maxCount)} PDF, PNG or JPEG files; ${String(Math.max(room, 0))} more can be added.` : undefined}>
      <Stack gap={4}>
        <Show when={attachments.length === 0}>
          <Text id="txtNoCircularAttachments" tone="muted">No Attachments Yet.</Text>
        </Show>
        <Show when={attachments.length > 0}>
          <DataTable level="secondary" id="tblCircularAttachments" columns={columns} data={attachments} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false} hidePrint emptyTitle="No Attachments" />
        </Show>
        <Show when={canWrite && room > 0}>
          <FileDropzone
            id="fileCircularAttachments"
            label="Add Attachments"
            multiple
            value={files}
            onChange={choose}
            extensions={CIRCULAR_FILE_LIMITS.attachment.extensions}
            maxSizeMb={CIRCULAR_FILE_LIMITS.attachment.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadCircularAttachments" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={() => { void uploadAll() }}>{`Upload ${String(files.length)} File${files.length === 1 ? '' : 's'}`}</Button>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteCircularAttachment"
        open={toDelete !== null}
        title="Delete Attachment"
        message={toDelete ? `${toDelete.originalName} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
