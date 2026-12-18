import { useCallback, useMemo, useState } from 'react'
import { FileDown, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { ConfirmDialog, Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useCircularAttachmentDownload, useRemoveCircularAttachment } from '../hooks/useCircular'
import type { CircularFile } from '../types/Circular.types'
import { CIRCULAR_FILE_KIND, CIRCULAR_FILE_LIMITS, validateCircularFiles } from '../validators/Circular.validator'

export interface CircularAttachmentsCardProps {
  /** The saved circular, or undefined on the add page (nothing is stored yet). */
  circularId: number | undefined
  /** The stored attachments (kind 1), in their order. */
  attachments: CircularFile[]
  canWrite: boolean
  pageTitle: string
  /** `secondary` inside the Files section of the form; `primary` (the default) on the view page. */
  level?: 'primary' | 'secondary'
  /** The files picked and not sent yet (form only); the form's Save uploads them one by one. Left out, no dropzone is shown. */
  queued?: File[]
  onQueue?: (files: File[]) => void
  /** The form is saving: no attachment can be deleted meanwhile. */
  busy?: boolean
}

/**
 * The attachments of a circular: PDF, PNG or JPEG files of at most 1 MB, at most 10, downloaded through the API with the token (never a bare URL) and saved under their
 * original name. On the form a writer picks new ones (queued within the room left; the form's Save uploads them) and deletes a stored one at once after a confirmation.
 * Read only on the view page.
 */
export function CircularAttachmentsCard({ circularId, attachments, canWrite, pageTitle, level = 'primary', queued, onQueue, busy = false }: CircularAttachmentsCardProps) {
  //#region Hooks
  const { mutate: readFile } = useCircularAttachmentDownload()
  const remove = useRemoveCircularAttachment()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<CircularFile | null>(null)
  //#endregion

  //#region Functions
  const room = CIRCULAR_FILE_LIMITS.attachment.maxCount - attachments.length
  const canQueue = canWrite && queued !== undefined && onQueue !== undefined
  const Card = level === 'secondary' ? SecondaryCard : PrimaryCard
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateCircularFiles(attachments, next, CIRCULAR_FILE_KIND.attachment)
    if (check.message) notify.warning(pageTitle, check.message)
    onQueue?.(check.accepted)
  }

  const download = useCallback((attachment: CircularFile) => {
    if (circularId === undefined) return
    readFile({ circularId, fileId: attachment.id }, {
      onSuccess: (file) => { saveFile(file, attachment.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [circularId, readFile, pageTitle])

  const confirmDelete = () => {
    if (!toDelete || circularId === undefined) return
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
      ...(canWrite && !busy
        ? [{ key: 'delete', id: 'menuItemDeleteCircularAttachment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ], (row) => row.originalName),
  ], [canWrite, busy, download])
  //#endregion

  //#region Render
  const body = (
    <>
      <Stack gap={4}>
        <Show when={level === 'primary' && attachments.length === 0}>
          <Text id="txtNoCircularAttachments" tone="muted">No Attachments Yet.</Text>
        </Show>
        <Show when={attachments.length > 0}>
          <DataTable level={level === 'secondary' ? 'tertiary' : 'secondary'} id="tblCircularAttachments" columns={columns} data={attachments} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false} hidePrint emptyTitle="No Attachments" />
        </Show>
        <Show when={canQueue && room > 0}>
          <FileDropzone
            id="fileCircularAttachments"
            label="Add Attachments"
            multiple
            value={queued ?? []}
            onChange={choose}
            extensions={CIRCULAR_FILE_LIMITS.attachment.extensions}
            maxSizeMb={CIRCULAR_FILE_LIMITS.attachment.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteCircularAttachment"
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
    ? body
    : (
      <Card
        id="sectionCircularAttachments"
        title="Attachments"
        description={canQueue ? `Up to ${String(CIRCULAR_FILE_LIMITS.attachment.maxCount)} PDF, PNG or JPEG files, uploaded when the circular is saved; ${String(Math.max(room, 0))} more can be added.` : undefined}
      >
        {body}
      </Card>
    )
  //#endregion
}
