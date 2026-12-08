import { useCallback, useMemo, useState } from 'react'
import { Download, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { ConfirmDialog, Icon } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { formatFileSize } from '@app/utilities/fileSize'
import { useDownloadMeetingAttachment, useRemoveMeetingAttachment, useUploadMeetingAttachment } from '../../hooks/useMeetings'
import type { MeetingAttachment } from '../../types/Meeting.types'
import type { ActivityOwnerConfig } from '../../utils/activityUtils'
import { MEETING_FILE_LIMITS, validateMeetingAttachment } from '../../validators/Meeting.validator'

export interface MeetingAttachmentsCardProps {
  owner: ActivityOwnerConfig
  meetingId: number
  attachments: readonly MeetingAttachment[]
  /** The title of the page, used for the toasts. */
  pageTitle: string
  /** A file can be added or removed (the user may write and the ministry is active). */
  canWrite: boolean
}

/**
 * The attachments of a saved meeting: its PDF files with download and, for a writer, remove, and the upload box. Unlike the other fields, every change here is sent at once and answers
 * with its own message; the meeting form's Save is not involved. A file is checked in the browser (PDF, under 3 MB) before it is sent and again by the server.
 */
export function MeetingAttachmentsCard({ owner, meetingId, attachments, pageTitle, canWrite }: MeetingAttachmentsCardProps) {
  //#region Hooks
  const upload = useUploadMeetingAttachment(owner, meetingId)
  const remove = useRemoveMeetingAttachment(owner, meetingId)
  const { mutate: downloadFile, isPending: isDownloading } = useDownloadMeetingAttachment(owner, meetingId)
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<MeetingAttachment | null>(null)
  //#endregion

  //#region Handlers
  const handleFiles = (files: File[]) => {
    const file = files[0]
    if (!file) return
    const problem = validateMeetingAttachment(file)
    if (problem) { notify.error(pageTitle, problem); return }
    upload.mutate(file, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const handleDownload = useCallback((attachment: MeetingAttachment) => {
    downloadFile(attachment.id, {
      onSuccess: (file) => { downloadBlob(file, attachment.originalFileName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [downloadFile, pageTitle])

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MeetingAttachment>[]>(() => [
    { id: 'originalFileName', header: 'File', accessorKey: 'originalFileName' },
    { id: 'sizeBytes', header: 'Size', accessorFn: (attachment) => formatFileSize(attachment.sizeBytes), meta: { align: 'right' } },
    actionsColumn<MeetingAttachment>((attachment) => [
      { key: 'download', id: 'menuItemDownloadAttachment', label: 'Download', icon: <Icon as={Download} />, onSelect: () => { handleDownload(attachment) } },
      ...(canWrite ? [{ key: 'delete', id: 'menuItemDeleteAttachment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(attachment) } }] : []),
    ]),
  ], [canWrite, handleDownload])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <DataTable level="secondary" id="tblMeetingAttachments" columns={columns} data={[...attachments]} getRowId={(attachment) => String(attachment.id)} loading={upload.isPending || remove.isPending || isDownloading} searchable={false} columnMenu={false} emptyTitle="No Attachments Added" />
      <Show when={canWrite && attachments.length < MEETING_FILE_LIMITS.maxFiles}>
        <FileDropzone id="fileMeetingAttachment" label="Attach PDF" value={[]} onChange={handleFiles} extensions={MEETING_FILE_LIMITS.extensions} maxSizeMb={MEETING_FILE_LIMITS.maxSizeMb} onReject={(message) => { notify.error(pageTitle, message) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteAttachment"
        open={toDelete !== null}
        title="Delete Attachment"
        message="Are you sure to delete this Attachment? This cannot be undone."
        recordName={toDelete?.originalFileName}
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
