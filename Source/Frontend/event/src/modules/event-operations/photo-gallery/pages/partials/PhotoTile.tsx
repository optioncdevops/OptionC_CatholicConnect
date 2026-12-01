import { Maximize2, Trash2 } from '@app/components/icons/fontAwesome'
import { Row } from '@app/components/layout'
import { Icon, IconButton, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { usePhoto } from '../../hooks/usePhotoGallery'
import type { EventPhoto } from '../../types/PhotoGallery.types'

export interface PhotoTileProps {
  eventId: number
  photo: EventPhoto
  /** False when the photo cannot be deleted (Read Only role, Completed event, module off): no Delete button. */
  canDelete: boolean
  onView: (photo: EventPhoto) => void
  onDelete: (photo: EventPhoto) => void
}

/** One photo of the gallery: its file from the API scaled into the tile (there are no thumbnails), the upload date, View and (when allowed) Delete. */
export function PhotoTile({ eventId, photo, canDelete, onView, onDelete }: PhotoTileProps) {
  //#region Hooks
  const file = usePhoto(eventId, photo.id)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return (
    <ImagePreview
      id={`imgPhoto${String(photo.id)}`}
      src={url}
      alt={`Photo ${String(photo.id)}`}
      caption={formatDate(photo.createdAt)}
      loading={file.isLoading}
      aspect="photo"
      actions={
        <Row gap={1}>
          <IconButton id={`btnViewPhoto${String(photo.id)}`} label="View Photo" size="sm" icon={<Icon as={Maximize2} />} onClick={() => { onView(photo) }} />
          {canDelete && <IconButton id={`btnDeletePhoto${String(photo.id)}`} label="Delete Photo" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { onDelete(photo) }} />}
        </Row>
      }
    />
  )
  //#endregion
}
