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
import { useNewsFileDownload, useRemoveNewsFile, useUploadNewsFile } from '../hooks/useNews'
import type { NewsFile } from '../types/News.types'
import { NEWS_FILE_KIND, NEWS_FILE_LIMITS, validateNewsFiles } from '../validators/News.validator'

export interface NewsAttachmentsCardProps {
  newsId: number
  /** The stored attachments (kind 2), in their order. */
  attachments: NewsFile[]
  canWrite: boolean
  pageTitle: string
}

/**
 * The attachments of a news item: PDF files of at most 10 MB, at most 10, downloaded through the API with the token (never a bare URL); a writer sends new ones
 * one by one and removes one after a confirmation. Read only on the view page.
 */
export function NewsAttachmentsCard({ newsId, attachments, canWrite, pageTitle }: NewsAttachmentsCardProps) {
  //#region Hooks
  const { mutate: openFile } = useNewsFileDownload()
  const upload = useUploadNewsFile()
  const remove = useRemoveNewsFile()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<NewsFile | null>(null)
  //#endregion

  //#region Functions
  const room = NEWS_FILE_LIMITS.attachment.maxCount - attachments.length
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateNewsFiles(attachments, next, NEWS_FILE_KIND.attachment)
    if (check.message) notify.warning(pageTitle, check.message)
    setFiles(check.accepted)
  }

  const uploadAll = async () => {
    for (const file of files) {
      try {
        notify.result(pageTitle, await upload.mutateAsync({ newsId, kind: NEWS_FILE_KIND.attachment, file }))
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(pageTitle, e)
        return
      }
    }
  }

  const download = useCallback((attachment: NewsFile) => {
    openFile({ newsId, fileId: attachment.id }, {
      onSuccess: (file) => { saveFile(file, attachment.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [newsId, openFile, pageTitle])

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ newsId, fileId: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<NewsFile>[]>(() => [
    { id: 'originalName', header: 'File Name', accessorKey: 'originalName', enableSorting: false },
    { id: 'sizeBytes', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes), enableSorting: false },
    actionsColumn<NewsFile>((row) => [
      { key: 'download', id: 'menuItemDownloadNewsAttachment', label: 'Download', icon: <Icon as={FileDown} />, onSelect: () => { download(row) } },
      ...(canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteNewsAttachment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [canWrite, download])
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionNewsAttachments" title="Attachments" description={canWrite ? `Up to ${String(NEWS_FILE_LIMITS.attachment.maxCount)} PDF files; ${String(Math.max(room, 0))} more can be added.` : undefined}>
      <Stack gap={4}>
        <Show when={attachments.length === 0}>
          <Text id="txtNoNewsAttachments" tone="muted">No Attachments Yet.</Text>
        </Show>
        <Show when={attachments.length > 0}>
          <DataTable level="secondary" id="tblNewsAttachments" columns={columns} data={attachments} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false} hidePrint emptyTitle="No Attachments" />
        </Show>
        <Show when={canWrite && room > 0}>
          <FileDropzone
            id="fileNewsAttachments"
            label="Add PDF Files"
            multiple
            value={files}
            onChange={choose}
            extensions={NEWS_FILE_LIMITS.attachment.extensions}
            maxSizeMb={NEWS_FILE_LIMITS.attachment.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadNewsAttachments" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={() => { void uploadAll() }}>{`Upload ${String(files.length)} File${files.length === 1 ? '' : 's'}`}</Button>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteNewsAttachment"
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
