import { Button, ImagePreview, Modal } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { usePhoto } from '../../hooks/usePhotoGallery'
import type { EventPhoto } from '../../types/PhotoGallery.types'

export interface PhotoViewerModalProps {
  eventId: number
  /** The photo shown large. */
  photo: EventPhoto
  /** The photos of the page, in the order shown: Previous and Next walk through them (the legacy gallery did the same). */
  photos: readonly EventPhoto[]
  /** Called with the photo to show when Previous or Next is pressed. */
  onChange: (photo: EventPhoto) => void
  onClose: () => void
}

/** The lightbox of the gallery: one photo at full size inside the dialog (the whole image, never cropped), with Previous and Next through the photos of the page. The file is the one the tile loaded. */
export function PhotoViewerModal({ eventId, photo, photos, onChange, onClose }: PhotoViewerModalProps) {
  //#region Hooks
  const file = usePhoto(eventId, photo.id)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Functions
  const index = photos.findIndex((item) => item.id === photo.id)
  const previous = index > 0 ? photos[index - 1] : undefined
  const next = index >= 0 ? photos[index + 1] : undefined
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgViewPhoto"
      open
      onClose={onClose}
      title="View Photo"
      size="xl"
      footer={(
        <>
          <Button id="btnPreviousPhoto" variant="outline" disabled={previous === undefined} onClick={() => { if (previous) onChange(previous) }}>Previous</Button>
          <Button id="btnNextPhoto" variant="outline" disabled={next === undefined} onClick={() => { if (next) onChange(next) }}>Next</Button>
        </>
      )}
    >
      <ImagePreview id={`imgPhotoLarge${String(photo.id)}`} src={url} alt={`Photo ${String(photo.id)}`} caption={formatDate(photo.createdAt)} loading={file.isLoading} aspect="photo" fit="contain" />
    </Modal>
  )
  //#endregion
}
