import { useState, type ReactNode } from 'react'
import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { ConfirmDialog, Icon, IconButton, PrimaryCard } from '@app/components/ui'
import { useRemoveEventFile } from '../hooks/useEvents'
import type { EventFile } from '../types/Event.types'
import { EVENT_FILE_KIND, EVENT_FILE_LIMITS, validateEventFiles } from '../validators/Event.validator'
import { EventGalleryTile } from './EventImageTile'

export interface EventGalleryCardProps {
  /** The saved event, or `undefined` on the add page (nothing is stored yet). */
  eventId: number | undefined
  /** The stored gallery images (kind 1), in their order. */
  images: EventFile[]
  canWrite: boolean
  pageTitle: string
  /** The images chosen and not sent yet (the form): the form page sends them after the event is saved. Left out on the view page. */
  queued?: File[]
  onQueue?: (files: File[]) => void
  /** The form is being saved: Delete waits. */
  disabled?: boolean
  /** `secondary` inside the Files section of the form; `primary` (default) on the view page. */
  level?: 'primary' | 'secondary'
}

/**
 * The gallery of an event: JPEG or PNG images of at most 5 MB, at most 20 stored and queued together. In the form a writer queues new images (Save sends them one
 * by one) and deletes a stored one at once after a confirmation. Read only on the view page.
 */
export function EventGalleryCard({ eventId, images, canWrite, pageTitle, queued = [], onQueue, disabled, level = 'primary' }: EventGalleryCardProps) {
  //#region Hooks
  const remove = useRemoveEventFile()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [toDelete, setToDelete] = useState<EventFile | null>(null)
  //#endregion

  //#region Functions
  const room = EVENT_FILE_LIMITS.image.maxCount - images.length - queued.length
  const canQueue = canWrite && onQueue !== undefined
  const description = canQueue ? `Up to ${String(EVENT_FILE_LIMITS.image.maxCount)} images; ${String(Math.max(room, 0))} more can be added.` : undefined
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateEventFiles(images, next, EVENT_FILE_KIND.image)
    setError(check.message)
    onQueue?.(check.accepted)
  }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    remove.mutate({ eventId, fileId: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  const content: ReactNode = (
    <>
      <Stack gap={4}>
        <Show when={images.length === 0 || eventId === undefined}>
          <Text id="txtNoEventGalleryImages" tone="muted">No Gallery Images Yet.</Text>
        </Show>
        <Show when={images.length > 0 && eventId !== undefined}>
          <Grid cols={3}>
            {images.map((image) => (
              <EventGalleryTile
                key={image.id}
                eventId={eventId ?? 0}
                fileId={image.id}
                name={image.originalName}
                actions={canWrite ? <IconButton id={`btnDeleteEventImage${String(image.id)}`} label={`Delete ${image.originalName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} disabled={disabled} onClick={() => { setToDelete(image) }} /> : undefined}
              />
            ))}
          </Grid>
        </Show>
        <Show when={canQueue && images.length < EVENT_FILE_LIMITS.image.maxCount}>
          <FileDropzone
            id="fileEventGalleryImages"
            label="Add Gallery Images"
            multiple
            value={queued}
            onChange={choose}
            error={error}
            extensions={EVENT_FILE_LIMITS.image.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.image.maxSizeMb}
          />
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteEventImage"
        open={toDelete !== null}
        title="Delete Gallery Image"
        message="Are you sure to delete this Gallery Image? This cannot be undone."
        recordName={toDelete?.originalName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </>
  )
  return level === 'secondary'
    ? <FormSection id="sectionEventGallery" title="Gallery Images" description={description} level="secondary">{content}</FormSection>
    : <PrimaryCard id="sectionEventGallery" title="Gallery Images" description={description}>{content}</PrimaryCard>
  //#endregion
}
