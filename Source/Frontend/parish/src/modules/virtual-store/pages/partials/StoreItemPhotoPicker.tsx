import { useState } from 'react'
import { ArrowLeft, ArrowRight, Eye, Trash2 } from '@app/components/icons/fontAwesome'
import { FileDropzone } from '@app/components/formControls'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, IconButton, ImagePreview, Modal } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { STORE_FILE_LIMITS } from '../../validators/VirtualStore.validator'

export interface StoreItemPhotoPickerProps {
  /** The photos chosen so far, in the order they will be saved (the first one is the main photo). */
  value: File[]
  onChange: (files: File[]) => void
  onReject: (message: string) => void
  /** The Add Item form disables the picker while the item is being saved. */
  disabled?: boolean
}

interface PhotoThumbProps {
  file: File
  index: number
  last: boolean
  disabled: boolean
  onPreview: (file: File) => void
  onMove: (index: number, step: number) => void
  onRemove: (index: number) => void
}

/** One chosen photo as a compact thumbnail with its preview, move earlier, move later and remove buttons. */
function PhotoThumb({ file, index, last, disabled, onPreview, onMove, onRemove }: PhotoThumbProps) {
  //#region Hooks
  const url = useObjectUrl(file)
  //#endregion

  //#region Render
  return (
    <ImagePreview
      id={`imgStoreNewPhoto${String(index + 1)}`}
      src={url}
      alt={file.name}
      aspect="thumb"
      caption={index === 0 ? `Main: ${file.name}` : file.name}
      actions={(
        <Row gap={1}>
          <IconButton id={`btnPreviewStoreNewPhoto${String(index + 1)}`} label={`Preview ${file.name}`} size="sm" icon={<Icon as={Eye} />} onClick={() => { onPreview(file) }} />
          <IconButton id={`btnMoveStoreNewPhotoUp${String(index + 1)}`} label={`Move ${file.name} Earlier`} size="sm" icon={<Icon as={ArrowLeft} />} disabled={disabled || index === 0} onClick={() => { onMove(index, -1) }} />
          <IconButton id={`btnMoveStoreNewPhotoDown${String(index + 1)}`} label={`Move ${file.name} Later`} size="sm" icon={<Icon as={ArrowRight} />} disabled={disabled || last} onClick={() => { onMove(index, 1) }} />
          <IconButton id={`btnRemoveStoreNewPhoto${String(index + 1)}`} label={`Remove ${file.name}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} disabled={disabled} onClick={() => { onRemove(index) }} />
        </Row>
      )}
    />
  )
  //#endregion
}

/** The full-size view of one chosen photo. */
function PhotoPreviewModal({ file, onClose }: { file: File | null; onClose: () => void }) {
  //#region Hooks
  const url = useObjectUrl(file)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgPreviewStoreNewPhoto" open={file !== null} onClose={onClose} title="Photo Preview" size="lg" footer={<Button id="btnClosePreviewStoreNewPhoto" variant="outline" onClick={onClose}>Close</Button>}>
      <ImagePreview id="imgStoreNewPhotoPreview" src={url} alt={file?.name ?? 'Photo'} aspect="photo" fit="contain" />
    </Modal>
  )
  //#endregion
}

/**
 * The photos of a new item: a drag-and-drop area on the left and, on the right, the chosen photos one after another as compact thumbnails that can be previewed, moved
 * earlier or later (the first is the main photo, the order is the order they are saved in) and removed. Nothing is sent here; the save sends the files.
 */
export function StoreItemPhotoPicker({ value, onChange, onReject, disabled = false }: StoreItemPhotoPickerProps) {
  //#region States
  const [preview, setPreview] = useState<File | null>(null)
  //#endregion

  //#region Handlers
  const add = (added: File[]) => {
    const room = STORE_FILE_LIMITS.maxImages - value.length
    if (added.length > room) onReject(`Up to ${String(STORE_FILE_LIMITS.maxImages)} photos can be added.`)
    onChange([...value, ...added.slice(0, Math.max(room, 0))])
  }

  const move = (index: number, step: number) => {
    const next = [...value]
    const [moved] = next.splice(index, 1)
    if (moved === undefined) return
    next.splice(index + step, 0, moved)
    onChange(next)
  }

  const remove = (index: number) => { onChange(value.filter((_, position) => position !== index)) }
  //#endregion

  //#region Render
  return (
    <Grid cols={2} gap={6}>
      <Stack gap={2}>
        <FileDropzone
          id="fileStoreItemNewPhotos"
          label="Add Photos"
          multiple
          value={[]}
          onChange={add}
          hint={`Up to ${String(STORE_FILE_LIMITS.maxImages)} JPEG or PNG photos. The first one is the main photo.`}
          extensions={STORE_FILE_LIMITS.extensions}
          maxSizeMb={STORE_FILE_LIMITS.maxSizeMb}
          onReject={onReject}
        />
      </Stack>
      <Stack gap={2}>
        <Show when={value.length === 0}>
          <Text id="txtNoStoreNewPhotos" tone="muted">No Photos Chosen Yet.</Text>
        </Show>
        <Row gap={3} wrap align="start">
          {value.map((file, index) => (
            <PhotoThumb key={`${file.name}-${String(file.size)}-${String(file.lastModified)}`} file={file} index={index} last={index === value.length - 1} disabled={disabled} onPreview={setPreview} onMove={move} onRemove={remove} />
          ))}
        </Row>
      </Stack>
      <PhotoPreviewModal file={preview} onClose={() => { setPreview(null) }} />
    </Grid>
  )
  //#endregion
}
