import { useState } from 'react'
import { FileDown, Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useCircularFileDownload, useRemoveCircularFile } from '../../hooks/useCircular'
import type { CircularFile } from '../../types/Circular.types'
import { CIRCULAR_FILE_KIND, CIRCULAR_FILE_LIMITS, validateCircularFiles } from '../../validators/Circular.validator'

export interface CircularFileCardProps {
  /** The saved circular, or undefined on the add page (nothing is stored yet). */
  circularId: number | undefined
  /** The stored circular file (kind 2), when there is one. */
  circularFile: CircularFile | undefined
  canWrite: boolean
  /** The circular is published: its file can be replaced but not removed (the server refuses it too). */
  isPublished: boolean
  /** The file picked and not sent yet; the form's Save uploads it. */
  queued: File[]
  onQueue: (files: File[]) => void
  /** The publish rule of the form ("Upload The Circular File Before Publishing."), shown on the dropzone. */
  error: string | undefined
  /** The chosen status is Published and no file is stored: the dropzone is marked required. */
  required: boolean
  /** The form is saving: the stored file cannot be removed meanwhile. */
  busy: boolean
  pageTitle: string
}

/**
 * The circular file of the form (inside its Files section): one PDF of at most 10 MB. A writer picks a file that the form's Save uploads (it replaces the stored one);
 * the stored file is downloaded through the API with the token (never a bare URL) and, while the circular is not published, removed at once after a confirmation. The
 * server refuses to publish a circular without its file.
 */
export function CircularFileCard({ circularId, circularFile, canWrite, isPublished, queued, onQueue, error, required, busy, pageTitle }: CircularFileCardProps) {
  //#region Hooks
  const { mutate: readFile, isPending: isDownloading } = useCircularFileDownload()
  const remove = useRemoveCircularFile()
  //#endregion

  //#region States
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateCircularFiles([], next, CIRCULAR_FILE_KIND.circularFile)
    if (check.message) notify.warning(pageTitle, check.message)
    onQueue(check.accepted)
  }

  const download = () => {
    if (!circularFile || circularId === undefined) return
    readFile(circularId, {
      onSuccess: (file) => { saveFile(file, circularFile.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeCircularFile = () => {
    if (circularId === undefined) return
    remove.mutate(circularId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="sectionCircularFile" title="Circular File" description={canWrite ? 'One PDF file, uploaded when the circular is saved; a new file replaces the current one. A circular is published only with its file.' : undefined}>
      <Stack gap={4}>
        <Show when={circularFile} fallback={<Text id="txtNoCircularFile" tone="muted">No Circular File Yet.</Text>}>
          <Row gap={3} wrap>
            <Text id="txtCircularFileName" as="span">{circularFile ? `${circularFile.originalName} (${formatFileSize(circularFile.sizeBytes)})` : ''}</Text>
            <Button id="btnDownloadCircularFile" variant="outline" startIcon={<Icon as={FileDown} />} loading={isDownloading} onClick={download}>Download File</Button>
            <Show when={canWrite && circularFile && !isPublished}>
              <Button id="btnRemoveCircularFile" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy} onClick={() => { setConfirmRemove(true) }}>Remove File</Button>
            </Show>
          </Row>
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileCircularFile"
            label={circularFile ? 'Replace File' : 'Upload File'}
            value={queued}
            onChange={choose}
            error={error}
            required={required}
            extensions={CIRCULAR_FILE_LIMITS.circularFile.extensions}
            maxSizeMb={CIRCULAR_FILE_LIMITS.circularFile.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveCircularFile"
        open={confirmRemove}
        title="Remove Circular File"
        message="Are you sure to delete this Circular File? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeCircularFile}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </SecondaryCard>
  )
  //#endregion
}
