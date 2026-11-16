import { ImagePreview, Modal } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { usePhoto } from '../../hooks/usePhotoGallery'
import type { EventPhoto } from '../../types/PhotoGallery.types'

export interface PhotoViewerModalProps {
  eventId: number
  /** The photo shown large. */
  photo: EventPhoto
  onClose: () => void
}

/** The lightbox of the gallery: one photo at full size inside the dialog (the whole image, never cropped). The file is the one the tile loaded. */
export function PhotoViewerModal({ eventId, photo, onClose }: PhotoViewerModalProps) {
  //#region Hooks
  const file = usePhoto(eventId, photo.id)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgViewPhoto"
      open
      onClose={onClose}
      title="View Photo"
      size="xl"
    >
      <ImagePreview id={`imgPhotoLarge${String(photo.id)}`} src={url} alt={`Photo ${String(photo.id)}`} caption={formatDate(photo.createdAt)} loading={file.isLoading} aspect="photo" fit="contain" />
    </Modal>
  )
  //#endregion
}
