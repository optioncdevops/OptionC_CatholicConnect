import { useState } from 'react'
import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { NewsBannerTile } from '../../components/NewsImageTile'
import { useRemoveNewsBanner } from '../../hooks/useNews'
import { NEWS_FILE_KIND, NEWS_FILE_LIMITS, validateNewsFiles } from '../../validators/News.validator'

export interface NewsBannerCardProps {
  /** The saved item, or `undefined` on the add page (nothing stored yet). */
  newsId: number | undefined
  hasBanner: boolean
  bannerName: string | null
  canWrite: boolean
  pageTitle: string
  /** The banner picked and not sent yet: the form sends it after its save. */
  queued: File[]
  onQueue: (files: File[]) => void
  /** The form is being saved: Remove Banner waits. */
  busy: boolean
}

/**
 * The banner group of the news form's Files section: the current image, a dropzone that queues a JPEG or PNG of at most 5 MB (sent by Save, replacing the
 * current one) and Remove Banner, which deletes the stored banner at once after a confirmation.
 */
export function NewsBannerCard({ newsId, hasBanner, bannerName, canWrite, pageTitle, queued, onQueue, busy }: NewsBannerCardProps) {
  //#region Hooks
  const remove = useRemoveNewsBanner()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Functions
  const stored = newsId !== undefined && hasBanner
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateNewsFiles([], next, NEWS_FILE_KIND.image)
    setError(check.message)
    onQueue(check.accepted.slice(0, 1))
  }

  const removeBanner = () => {
    if (newsId === undefined) return
    remove.mutate(newsId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionNewsBanner" title="Banner" level="secondary">
      <Stack gap={4}>
        <Show when={stored} fallback={<Text id="txtNoNewsBanner" tone="muted">No Banner Yet.</Text>}>
          <NewsBannerTile newsId={newsId ?? 0} name={bannerName ?? 'Banner'} />
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileNewsBanner"
            label={stored ? 'Replace Banner' : 'Upload Banner'}
            value={queued}
            onChange={choose}
            error={error}
            extensions={NEWS_FILE_LIMITS.image.extensions}
            maxSizeMb={NEWS_FILE_LIMITS.image.maxSizeMb}
          />
          <Show when={stored}>
            <Row gap={2}>
              <Button id="btnRemoveNewsBanner" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy} onClick={() => { setConfirmRemove(true) }}>Remove Banner</Button>
            </Row>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveNewsBanner"
        open={confirmRemove}
        title="Remove Banner"
        message="Are you sure to delete this Banner? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeBanner}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </FormSection>
  )
  //#endregion
}
