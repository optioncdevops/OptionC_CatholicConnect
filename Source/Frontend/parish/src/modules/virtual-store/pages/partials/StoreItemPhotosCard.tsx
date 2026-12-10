import { useState } from 'react'
import { Check, Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { ConfirmDialog, Icon, IconButton, ImagePreview, PrimaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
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
/** A photo chosen but not yet uploaded, as a small thumbnail with a remove button. */
function PendingPhotoTile({ file, index, disabled, onRemove }: { file: File; index: number; disabled: boolean; onRemove: (file: File) => void }) {
  const url = useObjectUrl(file)
  return (
    <ImagePreview
      id={`imgStorePendingPhoto${String(index + 1)}`}
      src={url}
      alt={file.name}
      aspect="thumb"
      actions={<IconButton id={`btnRemoveStorePendingPhoto${String(index + 1)}`} label={`Remove ${file.name}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} disabled={disabled} onClick={() => { onRemove(file) }} />}
    />
  )
}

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

  const addFiles = (added: File[]) => {
    const space = Math.max(room - files.length, 0)
    if (added.length > space) notify.warning(pageTitle, `Up to ${String(STORE_FILE_LIMITS.maxImages)} photos can be added.`)
    const accepted = added.slice(0, space)
    if (accepted.length === 0) return
    setFiles((current) => [...current, ...accepted])
    void uploadAll(accepted)
  }

  const uploadAll = async (list: File[]) => {
    for (const file of list) {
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
      <Grid cols="1-2" gap={6}>
        <Show when={canWrite && room > 0} fallback={<Text id="txtStoreItemPhotosFull" tone="muted">The photo limit is reached.</Text>}>
          <Stack gap={3}>
            <FileDropzone
              id="fileStoreItemPhotos"
              label="Add Photos"
              multiple
              value={[]}
              onChange={addFiles}
              extensions={STORE_FILE_LIMITS.extensions}
              maxSizeMb={STORE_FILE_LIMITS.maxSizeMb}
              onReject={(message) => { notify.warning(pageTitle, message) }}
            />
          </Stack>
        </Show>
        <Stack gap={3}>
          <Show when={images.length === 0 && files.length === 0}>
            <Text id="txtNoStoreItemPhotos" tone="muted">No Photos Yet.</Text>
          </Show>
          <Row gap={3} wrap align="start">
            {images.map((image) => (
              <StoreItemImageTile
                key={image.id}
                itemId={itemId}
                imageId={image.id}
                name={image.originalFileName}
                scope="staff"
                aspect="thumb"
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
            {files.map((file, index) => (
              <PendingPhotoTile key={`${file.name}-${String(file.size)}-${String(file.lastModified)}`} file={file} index={index} disabled={add.isPending} onRemove={(removed) => { setFiles((current) => current.filter((item) => item !== removed)) }} />
            ))}
          </Row>
        </Stack>
      </Grid>
      <ConfirmDialog
        id="dlgDeleteStorePhoto"
        open={toDelete !== null}
        title="Delete Photo"
        message="Are you sure to delete this Photo? This cannot be undone."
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
