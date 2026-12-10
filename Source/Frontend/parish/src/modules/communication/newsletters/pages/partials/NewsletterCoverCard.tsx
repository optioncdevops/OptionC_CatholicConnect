import { useState } from 'react'
import type { Control } from 'react-hook-form'
import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FormFileDropzone, FormSection } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { NewsletterCoverTile } from '../../components/NewsletterCoverTile'
import { useRemoveNewsletterCover } from '../../hooks/useNewsletter'
import type { NewsletterFormValues } from '../../types/Newsletter.types'
import { NEWSLETTER_FILE_LIMITS } from '../../validators/Newsletter.validator'

export interface NewsletterCoverCardProps {
  control: Control<NewsletterFormValues>
  /** The saved newsletter; `undefined` on the add page (nothing stored yet). */
  newsletterId: number | undefined
  hasCover: boolean
  coverName: string | null
  canWrite: boolean
  /** The form is saving: the dropzone and Remove Cover wait. */
  busy: boolean
  pageTitle: string
}

/**
 * The Cover group of the form's Files section: the stored image, the cover queued for the next Save (PNG or JPEG of at most 5 MB; it replaces the stored one) and
 * Remove Cover, which deletes the stored image at once after a confirmation.
 */
export function NewsletterCoverCard({ control, newsletterId, hasCover, coverName, canWrite, busy, pageTitle }: NewsletterCoverCardProps) {
  //#region Hooks
  const remove = useRemoveNewsletterCover()
  //#endregion

  //#region States
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const removeCover = () => {
    if (newsletterId === undefined) return
    remove.mutate(newsletterId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  const stored = newsletterId !== undefined && hasCover
  return (
    <FormSection id="sectionNewsletterCover" title="Cover" level="secondary">
      <Show when={stored} fallback={<Text id="txtNoNewsletterCover" tone="muted">No Cover Yet.</Text>}>
        <NewsletterCoverTile newsletterId={newsletterId ?? 0} name={coverName ?? 'Cover'} />
      </Show>
      <Show when={canWrite}>
        <FormFileDropzone
          control={control}
          name="cover"
          id="fileNewsletterCover"
          label={stored ? 'Replace Cover' : 'Upload Cover'}
          extensions={NEWSLETTER_FILE_LIMITS.cover.extensions}
          maxSizeMb={NEWSLETTER_FILE_LIMITS.cover.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
          disabled={busy}
        />
        <Show when={stored}>
          <Row gap={2}>
            <Button id="btnRemoveNewsletterCover" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy} onClick={() => { setConfirmRemove(true) }}>Remove Cover</Button>
          </Row>
        </Show>
      </Show>
      <ConfirmDialog
        id="dlgRemoveNewsletterCover"
        open={confirmRemove}
        title="Remove Cover"
        message="Are you sure to delete this Cover? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeCover}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </FormSection>
  )
  //#endregion
}
