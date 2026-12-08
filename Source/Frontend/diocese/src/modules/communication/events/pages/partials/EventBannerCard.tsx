import { useState } from 'react'
import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { EventBannerTile } from '../../components/EventImageTile'
import { useRemoveEventBanner } from '../../hooks/useEvents'
import { EVENT_FILE_KIND, EVENT_FILE_LIMITS, validateEventFiles } from '../../validators/Event.validator'

export interface EventBannerCardProps {
  /** The saved event, or `undefined` on the add page (nothing is stored yet). */
  eventId: number | undefined
  hasBanner: boolean
  bannerName: string | null
  canWrite: boolean
  pageTitle: string
  /** The banner chosen and not sent yet: the form page sends it after the event is saved. */
  queued: File[]
  onQueue: (files: File[]) => void
  /** The form is being saved: Remove Banner waits. */
  disabled?: boolean
}

/**
 * The banner of an event inside the form (a secondary section of Files): the current image, the dropzone (JPEG or PNG of at most 5 MB, replacing the current
 * one) whose file is queued and sent by Save, and Remove Banner (immediate, after a confirmation).
 */
export function EventBannerCard({ eventId, hasBanner, bannerName, canWrite, pageTitle, queued, onQueue, disabled }: EventBannerCardProps) {
  //#region Hooks
  const remove = useRemoveEventBanner()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateEventFiles([], next, EVENT_FILE_KIND.image)
    setError(check.message)
    onQueue(check.accepted.slice(0, 1))
  }

  const removeBanner = () => {
    if (eventId === undefined) return
    remove.mutate(eventId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionEventBanner" title="Banner" level="secondary">
      <Stack gap={4}>
        <Show when={hasBanner && eventId !== undefined} fallback={<Text id="txtNoEventBanner" tone="muted">No Banner Yet.</Text>}>
          <EventBannerTile eventId={eventId ?? 0} name={bannerName ?? 'Banner'} />
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileEventBanner"
            label={hasBanner ? 'Replace Banner' : 'Upload Banner'}
            value={queued}
            onChange={choose}
            error={error}
            extensions={EVENT_FILE_LIMITS.image.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.image.maxSizeMb}
          />
          <Show when={hasBanner && eventId !== undefined}>
            <Row gap={2}>
              <Button id="btnRemoveEventBanner" variant="outline" startIcon={<Icon as={Trash2} />} disabled={disabled} onClick={() => { setConfirmRemove(true) }}>Remove Banner</Button>
            </Row>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveEventBanner"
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
