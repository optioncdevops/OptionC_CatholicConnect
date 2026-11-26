import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, IconButton, PrimaryCard } from '@app/components/ui'
import { useRemoveEventFile, useUploadEventFile } from '../hooks/useEvents'
import type { EventFile } from '../types/Event.types'
import { EVENT_FILE_KIND, EVENT_FILE_LIMITS, validateEventFiles } from '../validators/Event.validator'
import { EventGalleryTile } from './EventImageTile'

export interface EventGalleryCardProps {
  eventId: number
  /** The stored gallery images (kind 1), in their order. */
  images: EventFile[]
  canWrite: boolean
  pageTitle: string
}

/** The gallery of an event: JPEG or PNG images of at most 5 MB, at most 20, sent one by one; a writer removes one after a confirmation. Read only on the view page. */
export function EventGalleryCard({ eventId, images, canWrite, pageTitle }: EventGalleryCardProps) {
  //#region Hooks
  const upload = useUploadEventFile()
  const remove = useRemoveEventFile()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<EventFile | null>(null)
  //#endregion

  //#region Functions
  const room = EVENT_FILE_LIMITS.image.maxCount - images.length
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateEventFiles(images, next, EVENT_FILE_KIND.image)
    if (check.message) notify.warning(pageTitle, check.message)
    setFiles(check.accepted)
  }

  const uploadAll = async () => {
    // One summary toast per batch: the API message of the last upload, or the failure that stopped the batch.
    let last: Awaited<ReturnType<typeof upload.mutateAsync>> | undefined
    for (const file of files) {
      try {
        last = await upload.mutateAsync({ eventId, kind: EVENT_FILE_KIND.image, file })
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(pageTitle, e)
        return
      }
    }
    if (last) notify.result(pageTitle, last)
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ eventId, fileId: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionEventGallery" title="Gallery Images" description={canWrite ? `Up to ${String(EVENT_FILE_LIMITS.image.maxCount)} images; ${String(Math.max(room, 0))} more can be added.` : undefined}>
      <Stack gap={4}>
        <Show when={images.length === 0}>
          <Text id="txtNoEventGalleryImages" tone="muted">No Gallery Images Yet.</Text>
        </Show>
        <Show when={images.length > 0}>
          <Grid cols={3}>
            {images.map((image) => (
              <EventGalleryTile
                key={image.id}
                eventId={eventId}
                fileId={image.id}
                name={image.originalName}
                actions={canWrite ? <IconButton id={`btnDeleteEventImage${String(image.id)}`} label={`Delete ${image.originalName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setToDelete(image) }} /> : undefined}
              />
            ))}
          </Grid>
        </Show>
        <Show when={canWrite && room > 0}>
          <FileDropzone
            id="fileEventGalleryImages"
            label="Add Gallery Images"
            multiple
            value={files}
            onChange={choose}
            extensions={EVENT_FILE_LIMITS.image.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.image.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadEventGalleryImages" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={() => { void uploadAll() }}>{`Upload ${String(files.length)} Image${files.length === 1 ? '' : 's'}`}</Button>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteEventImage"
        open={toDelete !== null}
        title="Delete Gallery Image"
        message={toDelete ? `${toDelete.originalName} Will Be Deleted. This Cannot Be Undone.` : ''}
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
