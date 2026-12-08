import { useCallback, useMemo, useState } from 'react'
import { FileDown, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { ConfirmDialog, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useMeetingAttachmentFile, useRemoveMeetingAttachment } from '../../hooks/useMeetings'
import type { MeetingAttachment, MeetingKind } from '../../types/Meeting.types'
import { MEETING_FILE_LIMITS, MEETING_MESSAGES } from '../../validators/Meeting.validator'

export interface AttachmentsCardProps {
  kind: MeetingKind
  /** The saved meeting; undefined while it is being added (its files are sent after the save). */
  meetingId?: number
  /** The stored attachments of the saved meeting. */
  attachments: MeetingAttachment[]
  /** The PDF files chosen and not sent yet (sent by the form after the meeting is saved). */
  files: File[]
  onFilesChange: (files: File[]) => void
  canWrite: boolean
  pageTitle: string
}

/**
 * The Attachments of the meeting form (legacy file input of `AddMeeting`): the stored PDF files, opened as a download or removed after a confirmation, and, for
 * a writer, the PDF files to send with the next save (each at most 3 MB, at most 5 per meeting; the API checks again).
 */
export function AttachmentsCard({ kind, meetingId, attachments, files, onFilesChange, canWrite, pageTitle }: AttachmentsCardProps) {
  //#region Hooks
  const { mutate: openFile } = useMeetingAttachmentFile(kind)
  const remove = useRemoveMeetingAttachment(kind)
  //#endregion

  //#region States
  const [toRemove, setToRemove] = useState<MeetingAttachment | null>(null)
  //#endregion

  //#region Functions
  const room = MEETING_FILE_LIMITS.maxCount - attachments.length
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    if (next.length > room) notify.warning(pageTitle, MEETING_MESSAGES.attachmentsTooMany)
    onFilesChange(next.slice(0, Math.max(room, 0)))
  }

  const download = useCallback((attachment: MeetingAttachment) => {
    if (meetingId === undefined) return
    openFile({ meetingId, id: attachment.id }, {
      onSuccess: (file) => { saveFile(file, attachment.originalFileName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [meetingId, openFile, pageTitle])

  const confirmRemove = () => {
    if (!toRemove || meetingId === undefined) return
    remove.mutate({ meetingId, id: toRemove.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToRemove(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MeetingAttachment>[]>(() => [
    { id: 'originalFileName', header: 'File Name', accessorKey: 'originalFileName', enableSorting: false },
    { id: 'sizeBytes', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes), enableSorting: false },
    actionsColumn<MeetingAttachment>((row) => [
      { key: 'open', id: 'menuItemOpenAttachment', label: 'Download', icon: <Icon as={FileDown} />, onSelect: () => { download(row) } },
      ...(canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteAttachment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToRemove(row) } }]
        : []),
    ]),
  ], [canWrite, download])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={attachments.length > 0}>
        <DataTable level="secondary" id="tblAttachments" columns={columns} data={attachments} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false} emptyTitle="No Attachments" />
      </Show>
      <Show when={canWrite && room > 0}>
        <FileDropzone
          id="fileAttachments"
          label="Attach PDF Files"
          multiple
          value={files}
          onChange={choose}
          extensions={MEETING_FILE_LIMITS.extensions}
          maxSizeMb={MEETING_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteAttachment"
        open={toRemove !== null}
        title="Delete Attachment"
        message="Are you sure to delete this Attachment? This cannot be undone."
        recordName={toRemove?.originalFileName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </Stack>
  )
  //#endregion
}
