import { useState } from 'react'
import { Check, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, IconButton, PrimaryCard } from '@app/components/ui'
import { useAddStoreItemImage, useRemoveStoreItemImage, useUpdateStoreMainImage } from '../../hooks/useVirtualStore'
import type { StoreItemImage } from '../../types/VirtualStore.types'
import { STORE_FILE_LIMITS } from '../../validators/VirtualStore.validator'
import { StoreItemImageTile } from './StoreItemImageTile'

export interface StoreItemPhotosCardProps {
  itemId: number
  images: StoreItemImage[]
  canWrite: boolean
  pageTitle: string
}

/** The photos of an item (JPEG or PNG of at most 2 MB, at most five, one marked Main): sent one by one, the main photo is the one the cards show, a photo is removed after a confirmation. */
export function StoreItemPhotosCard({ itemId, images, canWrite, pageTitle }: StoreItemPhotosCardProps) {
  //#region Hooks
  const add = useAddStoreItemImage()
  const remove = useRemoveStoreItemImage()
  const makeMain = useUpdateStoreMainImage()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<StoreItemImage | null>(null)
  //#endregion

  //#region Handlers
  const room = STORE_FILE_LIMITS.maxImages - images.length

  const uploadAll = async () => {
    for (const file of files) {
      try {
        notify.result(pageTitle, await add.mutateAsync({ itemId, file }))
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(pageTitle, e)
        return
      }
    }
  }

  const setMain = (image: StoreItemImage) => {
    makeMain.mutate({ itemId, imageId: image.id }, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ itemId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardStoreItemPhotos" title="Photos" description={`Up to ${String(STORE_FILE_LIMITS.maxImages)} photos; ${String(Math.max(room, 0))} more can be added. The main photo is the one the cards show.`}>
      <Stack gap={4}>
        <Show when={images.length === 0}>
          <Text id="txtNoStoreItemPhotos" tone="muted">No Photos Yet.</Text>
        </Show>
        <Show when={images.length > 0}>
          <Grid cols={3}>
            {images.map((image) => (
              <StoreItemImageTile
                key={image.id}
                itemId={itemId}
                imageId={image.id}
                name={image.originalFileName}
                scope="staff"
                aspect="square"
                caption={image.isMain ? `Main Photo: ${image.originalFileName}` : image.originalFileName}
                actions={canWrite ? (
                  <Row gap={1}>
                    <Show when={!image.isMain}>
                      <IconButton id={`btnMakeMainStorePhoto${String(image.id)}`} label={`Make ${image.originalFileName} The Main Photo`} size="sm" icon={<Icon as={Check} />} onClick={() => { setMain(image) }} />
                    </Show>
                    <IconButton id={`btnDeleteStorePhoto${String(image.id)}`} label={`Delete ${image.originalFileName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setToDelete(image) }} />
                  </Row>
                ) : undefined}
              />
            ))}
          </Grid>
        </Show>
        <Show when={canWrite && room > 0}>
          <FileDropzone
            id="fileStoreItemPhotos"
            label="Add Photos"
            multiple
            value={files}
            onChange={setFiles}
            extensions={STORE_FILE_LIMITS.extensions}
            maxSizeMb={STORE_FILE_LIMITS.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadStorePhotos" startIcon={<Icon as={UploadCloud} />} loading={add.isPending} onClick={() => { void uploadAll() }}>{`Upload ${String(files.length)} Photo${files.length === 1 ? '' : 's'}`}</Button>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteStorePhoto"
        open={toDelete !== null}
        title="Delete Photo"
        message={toDelete ? `${toDelete.originalFileName} Will Be Deleted. This Cannot Be Undone.` : ''}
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
