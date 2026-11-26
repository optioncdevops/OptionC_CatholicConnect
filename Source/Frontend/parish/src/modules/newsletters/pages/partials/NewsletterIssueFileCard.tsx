import { useState } from 'react'
import { FileDown, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useNewsletterIssueFileDownload, useRemoveNewsletterIssueFile, useUploadNewsletterIssueFile } from '../../hooks/useNewsletter'
import type { NewsletterFile } from '../../types/Newsletter.types'
import { NEWSLETTER_FILE_LIMITS, validateNewsletterFiles } from '../../validators/Newsletter.validator'

export interface NewsletterIssueFileCardProps {
  newsletterId: number
  /** The stored issue file (kind 2), when there is one. */
  issueFile: NewsletterFile | undefined
  canWrite: boolean
  /** The stored status is Published: the file can be replaced but not removed. */
  isPublished: boolean
  pageTitle: string
}

/**
 * The issue file of a saved file newsletter: one PDF, PNG or JPEG file of at most 10 MB, downloaded through the API with the token (never a bare URL). A writer sends a
 * new file (it replaces the stored one) and removes it after a confirmation. A published file newsletter needs its file: the server refuses to publish without it.
 */
export function NewsletterIssueFileCard({ newsletterId, issueFile, canWrite, isPublished, pageTitle }: NewsletterIssueFileCardProps) {
  //#region Hooks
  const { mutate: readFile, isPending: isDownloading } = useNewsletterIssueFileDownload()
  const upload = useUploadNewsletterIssueFile()
  const remove = useRemoveNewsletterIssueFile()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateNewsletterFiles(next, 'issueFile')
    if (check.message) notify.warning(pageTitle, check.message)
    setFiles(check.accepted)
  }

  const send = () => {
    const file = files[0]
    if (!file) return
    upload.mutate({ newsletterId, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const download = () => {
    if (!issueFile) return
    readFile(newsletterId, {
      onSuccess: (file) => { saveFile(file, issueFile.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeIssueFile = () => {
    remove.mutate(newsletterId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionNewsletterIssueFile" title="Newsletter File" description={canWrite ? 'One PDF, PNG or JPEG file; a new file replaces the current one.' : undefined}>
      <Stack gap={4}>
        <Show when={issueFile} fallback={<Text id="txtNoNewsletterIssueFile" tone="muted">No Newsletter File Yet.</Text>}>
          <Row gap={3} wrap>
            <Text id="txtNewsletterIssueFileName" as="span">{issueFile ? `${issueFile.originalName} (${formatFileSize(issueFile.sizeBytes)})` : ''}</Text>
            <Button id="btnDownloadNewsletterIssueFile" variant="outline" startIcon={<Icon as={FileDown} />} loading={isDownloading} onClick={download}>Download File</Button>
          </Row>
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileNewsletterIssueFile"
            label={issueFile ? 'Replace File' : 'Upload File'}
            value={files}
            onChange={choose}
            extensions={NEWSLETTER_FILE_LIMITS.issueFile.extensions}
            maxSizeMb={NEWSLETTER_FILE_LIMITS.issueFile.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Row gap={2}>
            <Show when={files.length > 0}>
              <Button id="btnUploadNewsletterIssueFile" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={send}>Upload File</Button>
            </Show>
            <Show when={issueFile && !isPublished}>
              <Button id="btnRemoveNewsletterIssueFile" variant="outline" startIcon={<Icon as={Trash2} />} disabled={upload.isPending} onClick={() => { setConfirmRemove(true) }}>Remove File</Button>
            </Show>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveNewsletterIssueFile"
        open={confirmRemove}
        title="Remove Newsletter File"
        message="The Newsletter File Will Be Deleted. This Cannot Be Undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeIssueFile}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
