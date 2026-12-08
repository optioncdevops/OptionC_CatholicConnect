import { useState } from 'react'
import type { Control } from 'react-hook-form'
import { FileDown, Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FormFileDropzone, FormSection } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useNewsletterIssueFileDownload, useRemoveNewsletterIssueFile } from '../../hooks/useNewsletter'
import type { NewsletterFile, NewsletterFormValues } from '../../types/Newsletter.types'
import { NEWSLETTER_FILE_LIMITS } from '../../validators/Newsletter.validator'

export interface NewsletterIssueFileCardProps {
  control: Control<NewsletterFormValues>
  /** The saved newsletter; `undefined` on the add page (nothing stored yet). */
  newsletterId: number | undefined
  /** The stored issue file (kind 2), when there is one. */
  issueFile: NewsletterFile | undefined
  /** The chosen status needs the file (a Published File newsletter) and none is stored: the control is marked required. */
  required: boolean
  canWrite: boolean
  /** The stored status is Published: the file can be replaced but not removed. */
  isPublished: boolean
  /** The form is saving: the dropzone and Remove File wait. */
  busy: boolean
  pageTitle: string
}

/**
 * The Newsletter File group of the form's Files section (a file newsletter): one PDF, PNG or JPEG file of at most 10 MB, queued for the next Save (it replaces the
 * stored one) and downloaded through the API with the token (never a bare URL). Remove File deletes the stored file at once after a confirmation (not while the stored newsletter is Published). A published file
 * newsletter needs its file: the server refuses to publish without it.
 */
export function NewsletterIssueFileCard({ control, newsletterId, issueFile, required, canWrite, isPublished, busy, pageTitle }: NewsletterIssueFileCardProps) {
  //#region Hooks
  const { mutate: readFile, isPending: isDownloading } = useNewsletterIssueFileDownload()
  const remove = useRemoveNewsletterIssueFile()
  //#endregion

  //#region States
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const download = () => {
    if (!issueFile || newsletterId === undefined) return
    readFile(newsletterId, {
      onSuccess: (file) => { saveFile(file, issueFile.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeIssueFile = () => {
    if (newsletterId === undefined) return
    remove.mutate(newsletterId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionNewsletterIssueFile" title="Newsletter File" level="secondary" description={canWrite ? 'One PDF, PNG or JPEG file; a new file replaces the current one.' : undefined}>
      <Show when={issueFile} fallback={<Text id="txtNoNewsletterIssueFile" tone="muted">No Newsletter File Yet.</Text>}>
        <Row gap={3} wrap>
          <Text id="txtNewsletterIssueFileName" as="span">{issueFile ? `${issueFile.originalName} (${formatFileSize(issueFile.sizeBytes)})` : ''}</Text>
          <Button id="btnDownloadNewsletterIssueFile" variant="outline" startIcon={<Icon as={FileDown} />} loading={isDownloading} onClick={download}>Download File</Button>
        </Row>
      </Show>
      <Show when={canWrite}>
        <FormFileDropzone
          control={control}
          name="issueFile"
          id="fileNewsletterIssueFile"
          label={issueFile ? 'Replace File' : 'Upload File'}
          required={required}
          extensions={NEWSLETTER_FILE_LIMITS.issueFile.extensions}
          maxSizeMb={NEWSLETTER_FILE_LIMITS.issueFile.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
          disabled={busy}
        />
        <Show when={issueFile && !isPublished}>
          <Row gap={2}>
            <Button id="btnRemoveNewsletterIssueFile" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy} onClick={() => { setConfirmRemove(true) }}>Remove File</Button>
          </Row>
        </Show>
      </Show>
      <ConfirmDialog
        id="dlgRemoveNewsletterIssueFile"
        open={confirmRemove}
        title="Remove Newsletter File"
        message="Are you sure to delete this Newsletter File? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeIssueFile}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </FormSection>
  )
  //#endregion
}
