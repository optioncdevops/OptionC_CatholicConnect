import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { NewsletterCoverTile } from '../../components/NewsletterCoverTile'
import { useRemoveNewsletterCover, useUploadNewsletterCover } from '../../hooks/useNewsletter'
import { NEWSLETTER_FILE_LIMITS, validateNewsletterFiles } from '../../validators/Newsletter.validator'

export interface NewsletterCoverCardProps {
  newsletterId: number
  hasCover: boolean
  coverName: string | null
  canWrite: boolean
  pageTitle: string
}

/** The cover of a saved newsletter: the current image, Upload Cover (PNG or JPEG of at most 5 MB, replacing the current one) and Remove Cover after a confirmation. */
export function NewsletterCoverCard({ newsletterId, hasCover, coverName, canWrite, pageTitle }: NewsletterCoverCardProps) {
  //#region Hooks
  const upload = useUploadNewsletterCover()
  const remove = useRemoveNewsletterCover()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateNewsletterFiles(next, 'cover')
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

  const removeCover = () => {
    remove.mutate(newsletterId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionNewsletterCover" title="Cover">
      <Stack gap={4}>
        <Show when={hasCover} fallback={<Text id="txtNoNewsletterCover" tone="muted">No Cover Yet.</Text>}>
          <NewsletterCoverTile newsletterId={newsletterId} name={coverName ?? 'Cover'} />
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileNewsletterCover"
            label={hasCover ? 'Replace Cover' : 'Upload Cover'}
            value={files}
            onChange={choose}
            extensions={NEWSLETTER_FILE_LIMITS.cover.extensions}
            maxSizeMb={NEWSLETTER_FILE_LIMITS.cover.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Row gap={2}>
            <Show when={files.length > 0}>
              <Button id="btnUploadNewsletterCover" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={send}>Upload Cover</Button>
            </Show>
            <Show when={hasCover}>
              <Button id="btnRemoveNewsletterCover" variant="outline" startIcon={<Icon as={Trash2} />} disabled={upload.isPending} onClick={() => { setConfirmRemove(true) }}>Remove Cover</Button>
            </Show>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveNewsletterCover"
        open={confirmRemove}
        title="Remove Cover"
        message="The Cover Will Be Deleted. This Cannot Be Undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeCover}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
