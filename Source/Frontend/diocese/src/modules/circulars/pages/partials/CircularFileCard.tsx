import { useState } from 'react'
import { FileDown, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useCircularFileDownload, useRemoveCircularFile, useUploadCircularFile } from '../../hooks/useCircular'
import type { CircularFile } from '../../types/Circular.types'
import { CIRCULAR_FILE_KIND, CIRCULAR_FILE_LIMITS, validateCircularFiles } from '../../validators/Circular.validator'

export interface CircularFileCardProps {
  circularId: number
  /** The stored circular file (kind 2), when there is one. */
  circularFile: CircularFile | undefined
  canWrite: boolean
  /** The circular is published: its file can be replaced but not removed (the server refuses it too). */
  isPublished: boolean
  pageTitle: string
}

/**
 * The circular file of a saved circular: one PDF of at most 10 MB, downloaded through the API with the token (never a bare URL) and saved under its original name. A
 * writer sends a new file (it replaces the stored one) and, while the circular is not published, removes it after a confirmation. The server refuses to publish a
 * circular without its file.
 */
export function CircularFileCard({ circularId, circularFile, canWrite, isPublished, pageTitle }: CircularFileCardProps) {
  //#region Hooks
  const { mutate: readFile, isPending: isDownloading } = useCircularFileDownload()
  const upload = useUploadCircularFile()
  const remove = useRemoveCircularFile()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateCircularFiles([], next, CIRCULAR_FILE_KIND.circularFile)
    if (check.message) notify.warning(pageTitle, check.message)
    setFiles(check.accepted)
  }

  const send = () => {
    const file = files[0]
    if (!file) return
    upload.mutate({ circularId, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const download = () => {
    if (!circularFile) return
    readFile(circularId, {
      onSuccess: (file) => { saveFile(file, circularFile.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeCircularFile = () => {
    remove.mutate(circularId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionCircularFile" title="Circular File" description={canWrite ? 'One PDF file; a new file replaces the current one. A circular is published only with its file.' : undefined}>
      <Stack gap={4}>
        <Show when={circularFile} fallback={<Text id="txtNoCircularFile" tone="muted">No Circular File Yet.</Text>}>
          <Row gap={3} wrap>
            <Text id="txtCircularFileName" as="span">{circularFile ? `${circularFile.originalName} (${formatFileSize(circularFile.sizeBytes)})` : ''}</Text>
            <Button id="btnDownloadCircularFile" variant="outline" startIcon={<Icon as={FileDown} />} loading={isDownloading} onClick={download}>Download File</Button>
          </Row>
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileCircularFile"
            label={circularFile ? 'Replace File' : 'Upload File'}
            value={files}
            onChange={choose}
            extensions={CIRCULAR_FILE_LIMITS.circularFile.extensions}
            maxSizeMb={CIRCULAR_FILE_LIMITS.circularFile.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Row gap={2}>
            <Show when={files.length > 0}>
              <Button id="btnUploadCircularFile" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={send}>Upload File</Button>
            </Show>
            <Show when={circularFile && !isPublished}>
              <Button id="btnRemoveCircularFile" variant="outline" startIcon={<Icon as={Trash2} />} disabled={upload.isPending} onClick={() => { setConfirmRemove(true) }}>Remove File</Button>
            </Show>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveCircularFile"
        open={confirmRemove}
        title="Remove Circular File"
        message="The Circular File Will Be Deleted. This Cannot Be Undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeCircularFile}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
