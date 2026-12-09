import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { FileDown, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useNewsFileDownload, useRemoveNewsFile } from '../hooks/useNews'
import type { NewsFile } from '../types/News.types'
import { NEWS_FILE_KIND, NEWS_FILE_LIMITS, validateNewsFiles } from '../validators/News.validator'

export interface NewsAttachmentsCardProps {
  /** The saved item, or `undefined` on the add page (nothing stored yet). */
  newsId: number | undefined
  /** The stored attachments (kind 2), in their order. */
  attachments: NewsFile[]
  canWrite: boolean
  pageTitle: string
  /** `primary` on the view page (a card of its own), `secondary` inside the form's Files section. */
  level?: 'primary' | 'secondary'
  /** The PDF files picked and not sent yet (the form sends them after its save); left out, no dropzone is shown. */
  queued?: File[]
  onQueue?: (files: File[]) => void
  /** The form is being saved: Delete waits. */
  busy?: boolean
}

/**
 * The attachments of a news item: PDF files of at most 10 MB, at most 10, downloaded through the API with the token (never a bare URL). On the form a writer
 * queues new ones (sent by Save) and deletes a stored one at once after a confirmation. Read only on the view page.
 */
export function NewsAttachmentsCard({ newsId, attachments, canWrite, pageTitle, level = 'primary', queued, onQueue, busy = false }: NewsAttachmentsCardProps) {
  //#region Hooks
  const { mutate: openFile } = useNewsFileDownload()
  const remove = useRemoveNewsFile()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [toDelete, setToDelete] = useState<NewsFile | null>(null)
  //#endregion

  //#region Functions
  const room = NEWS_FILE_LIMITS.attachment.maxCount - attachments.length
  const description = canWrite ? `Up to ${String(NEWS_FILE_LIMITS.attachment.maxCount)} PDF files; ${String(Math.max(room, 0))} more can be added.` : undefined
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateNewsFiles(attachments, next, NEWS_FILE_KIND.attachment)
    setError(check.message)
    onQueue?.(check.accepted)
  }

  const download = useCallback((attachment: NewsFile) => {
    if (newsId === undefined) return
    openFile({ newsId, fileId: attachment.id }, {
      onSuccess: (file) => { saveFile(file, attachment.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [newsId, openFile, pageTitle])

  const confirmDelete = () => {
    if (!toDelete || newsId === undefined) return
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
        ? [{ key: 'delete', id: 'menuItemDeleteNewsAttachment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: busy, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [busy, canWrite, download])
  //#endregion

  //#region Render
  const body: ReactNode = (
    <>
      <Stack gap={4}>
        <Show when={attachments.length === 0}>
          <Text id="txtNoNewsAttachments" tone="muted">No Attachments Yet.</Text>
        </Show>
        <Show when={attachments.length !== 0}>
          <DataTable level={level === 'secondary' ? 'tertiary' : 'secondary'} id="tblNewsAttachments" columns={columns} data={attachments} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false} hidePrint emptyTitle="No Attachments" />
        </Show>
        <Show when={canWrite && onQueue !== undefined && room > 0}>
          <FileDropzone
            id="fileNewsAttachments"
            label="Add PDF Files"
            multiple
            value={queued ?? []}
            onChange={choose}
            error={error}
            extensions={NEWS_FILE_LIMITS.attachment.extensions}
            maxSizeMb={NEWS_FILE_LIMITS.attachment.maxSizeMb}
          />
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteNewsAttachment"
        open={toDelete !== null}
        title="Delete Attachment"
        message="Are you sure to delete this Attachment? This cannot be undone."
        recordName={toDelete?.originalName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </>
  )
  return level === 'secondary'
    ? <FormSection id="sectionNewsAttachments" title="Attachments" description={description} level="secondary">{body}</FormSection>
    : <PrimaryCard id="sectionNewsAttachments" title="Attachments" description={description}>{body}</PrimaryCard>
  //#endregion
}
