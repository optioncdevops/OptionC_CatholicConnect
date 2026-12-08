import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { Button, PrimaryCard, ConfirmDialog, Icon, IconButton } from '@app/components/ui'
import { useAddConnectCardImage, useRemoveConnectCardImage } from '../../hooks/useConnectCards'
import type { ConnectCardImage } from '../../types/ConnectCard.types'
import { CONNECT_CARD_FILE_LIMITS, CONNECT_CARD_MESSAGES } from '../../validators/ConnectCard.validator'
import { GalleryTile } from './CardImageTile'

export interface GalleryImagesCardProps {
  cardId: number
  images: ConnectCardImage[]
  canWrite: boolean
  pageTitle: string
}

/** The images of a Gallery Card (legacy "Media"): JPEG or PNG of at most 2 MB, at most 10, sent one by one; the author removes one after a confirmation. */
export function GalleryImagesCard({ cardId, images, canWrite, pageTitle }: GalleryImagesCardProps) {
  //#region Hooks
  const add = useAddConnectCardImage()
  const remove = useRemoveConnectCardImage()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<ConnectCardImage | null>(null)
  //#endregion

  //#region Handlers
  const room = CONNECT_CARD_FILE_LIMITS.maxImages - images.length

  const uploadAll = async () => {
    for (const file of files) {
      try {
        notify.result(pageTitle, await add.mutateAsync({ cardId, file }))
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(pageTitle, e)
        return
      }
    }
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ cardId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Gallery Images" description={`Up to ${String(CONNECT_CARD_FILE_LIMITS.maxImages)} images; ${String(Math.max(room, 0))} more can be added.`}>
      <Stack gap={4}>
        <Show when={images.length === 0}>
          <Text id="txtNoGalleryImages" tone="muted">No Gallery Images Yet.</Text>
        </Show>
        <Show when={images.length > 0}>
          <Grid cols={3}>
            {images.map((image) => (
              <GalleryTile
                key={image.id}
                cardId={cardId}
                imageId={image.id}
                name={image.originalFileName}
                actions={canWrite ? <IconButton id={`btnDeleteGalleryImage${String(image.id)}`} label={`Delete ${image.originalFileName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setToDelete(image) }} /> : undefined}
              />
            ))}
          </Grid>
        </Show>
        <Show when={canWrite && room > 0}>
          <FileDropzone
            id="fileGalleryImages"
            label="Add Gallery Images"
            multiple
            value={files}
            onChange={(selected) => {
              if (selected.length > room) notify.warning(pageTitle, CONNECT_CARD_MESSAGES.tooManyImages)
              setFiles(selected.slice(0, Math.max(room, 0)))
            }}
            extensions={CONNECT_CARD_FILE_LIMITS.extensions}
            maxSizeMb={CONNECT_CARD_FILE_LIMITS.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadGalleryImages" startIcon={<Icon as={UploadCloud} />} loading={add.isPending} onClick={() => { void uploadAll() }}>{`Upload ${String(files.length)} Image${files.length === 1 ? '' : 's'}`}</Button>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteGalleryImage"
        open={toDelete !== null}
        title="Delete Gallery Image"
        message="Are you sure to delete this Gallery Image? This cannot be undone."
        recordName={toDelete?.originalFileName}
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