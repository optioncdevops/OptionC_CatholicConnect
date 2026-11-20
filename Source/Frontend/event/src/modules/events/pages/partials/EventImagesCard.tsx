import { useState } from 'react'
import { Trash2, UploadCloud } from 'lucide-react'
import { notify } from '@app/components/feedback'
import { FileUpload } from '@app/components/form'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { Button, PrimaryCard, ConfirmDialog, Icon, IconButton } from '@app/components/ui'
import { EventImageTile } from '../../components/EventImageTile'
import { useDeleteEventImage, useUploadEventImages } from '../../hooks/useEventFiles'
import type { EventImage } from '../../types/Event.types'
import { EVENT_FILE_LIMITS, validateEventImageBatch } from '../../validators/Event.validator'

export interface EventImagesCardProps {
  eventId: number
  images: EventImage[]
  /** True for a Completed event: the images are shown but cannot be added or deleted. */
  locked: boolean
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The Cover Images card of the event form: the stored images (at most 10) and, unless the event is locked, the upload of new ones (PNG or JPEG,
 * at most 2 MB each, sent in one request) and the delete of a stored one after a confirmation. The API checks every rule again.
 */
export function EventImagesCard({ eventId, images, locked, pageTitle }: EventImagesCardProps) {
  //#region Hooks
  const upload = useUploadEventImages()
  const remove = useDeleteEventImage()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<EventImage | null>(null)
  //#endregion

  //#region Functions
  const room = EVENT_FILE_LIMITS.maxImages - images.length
  //#endregion

  //#region Handlers
  const uploadAll = () => {
    const problem = validateEventImageBatch(files, images.length)
    if (problem) {
      notify.warning(pageTitle, problem)
      return
    }
    upload.mutate({ eventId, files }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ eventId, imageId: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Cover Images" description={`Up to ${String(EVENT_FILE_LIMITS.maxImages)} images. The first image is the cover. ${String(images.length)} / ${String(EVENT_FILE_LIMITS.maxImages)} added.`}>
      <Stack gap={4}>
        <Show when={images.length === 0}>
          <Text id="txtNoEventImages" tone="muted">No Cover Images Yet.</Text>
        </Show>
        <Show when={images.length > 0}>
          <Grid cols={3}>
            {images.map((image) => (
              <EventImageTile
                key={image.id}
                eventId={eventId}
                image={image}
                actions={locked ? undefined : <IconButton id={`btnDeleteEventImage${String(image.id)}`} label={`Delete ${image.fileName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setToDelete(image) }} />}
              />
            ))}
          </Grid>
        </Show>
        <Show when={!locked && room > 0}>
          <FileUpload
            id="fileEventImages"
            label="Upload Cover Images"
            multiple
            value={files}
            onChange={setFiles}
            extensions={EVENT_FILE_LIMITS.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.imageMaxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadEventImages" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={uploadAll}>{`Upload ${String(files.length)} Image${files.length === 1 ? '' : 's'}`}</Button>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteEventImage"
        open={toDelete !== null}
        title="Delete Cover Image"
        message={toDelete ? `${toDelete.fileName} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
