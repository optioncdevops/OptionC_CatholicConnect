import { useState } from 'react'
import { Upload } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useDeleteEventImage, useUploadEventImage } from '../../hooks/useEvents'
import type { EventImage } from '../../types/Event.types'
import { EVENT_FILE_LIMITS, EVENT_MESSAGES, canAddEventImage, validateEventImage } from '../../validators/Event.validator'
import { EventImageTile } from './EventImageTile'

interface EventImagesSectionProps {
  eventId: number
  images: readonly EventImage[]
  canWrite: boolean
  pageTitle: string
}

/**
 * The images of a saved event (edit only, as the organisation logo is uploaded after the save): the images in their order, each shown through
 * `Event/GetImage`; an Admin uploads one PNG or JPG of at most 1 MB at a time (at most 5 per event) and deletes an image after a confirmation.
 */
export function EventImagesSection({ eventId, images, canWrite, pageTitle }: EventImagesSectionProps) {
  //#region Hooks
  const upload = useUploadEventImage()
  const remove = useDeleteEventImage()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [fileError, setFileError] = useState<string>()
  const [toDelete, setToDelete] = useState<number | null>(null)
  const canAdd = canAddEventImage(images.length)
  //#endregion

  //#region Handlers
  const handleFiles = (next: File[]) => {
    setFiles(next)
    setFileError(undefined)
  }

  const handleUpload = () => {
    const file = files[0]
    if (!file) return
    const problem = canAdd ? validateEventImage(file) : EVENT_MESSAGES.imagesTooMany
    if (problem) {
      setFileError(problem)
      notify.error(pageTitle, problem)
      return
    }
    upload.mutate({ eventId, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirmDelete = () => {
    if (toDelete === null) return
    remove.mutate({ eventId, imageId: toDelete }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={images.length > 0} fallback={<Text id="txtNoEventImages" tone="muted">No images uploaded yet.</Text>}>
        <Grid cols={3}>
          {images.map((image, index) => (
            <EventImageTile
              key={image.eventImageId}
              eventId={eventId}
              imageId={image.eventImageId}
              caption={`Image ${String(index + 1)}`}
              canWrite={canWrite}
              onDelete={setToDelete}
            />
          ))}
        </Grid>
      </Show>
      <Show when={canWrite}>
        <Show when={canAdd} fallback={<Text id="txtEventImagesFull" tone="muted">{EVENT_MESSAGES.imagesTooMany}</Text>}>
          <FileDropzone
            id="fileEventImage"
            label="Event Image"
            value={files}
            onChange={handleFiles}
            extensions={EVENT_FILE_LIMITS.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.maxSizeMb}
            error={fileError}
          />
          <Row justify="end">
            <Button id="btnUploadEventImage" startIcon={<Icon as={Upload} />} disabled={files.length === 0} loading={upload.isPending} onClick={handleUpload}>Upload Image</Button>
          </Row>
        </Show>
      </Show>
      <ConfirmDialog
        id="dlgDeleteEventImage"
        open={toDelete !== null}
        title="Delete Image"
        message="Are you sure to delete this Image? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
