import { Trash2 } from '@app/components/icons/fontAwesome'
import { ImagePreview, IconButton, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { idToText } from '@app/utilities/valueConvert'
import { useEventImage } from '../../hooks/useEvents'

interface EventImageTileProps {
  eventId: number
  imageId: number
  /** The caption of the tile ("Image 1"). */
  caption: string
  canWrite: boolean
  onDelete: (imageId: number) => void
}

/** One image of an event: fetched through `Event/GetImage` (it needs the token) and shown as an object URL, with Delete for an Admin who may write. */
export function EventImageTile({ eventId, imageId, caption, canWrite, onDelete }: EventImageTileProps) {
  //#region Hooks
  const image = useEventImage(eventId, imageId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return (
    <ImagePreview
      id={`imgEventImage${idToText(imageId)}`}
      src={url}
      alt={caption}
      loading={image.isLoading}
      actions={canWrite
        ? <IconButton id={`ibtnDeleteEventImage${idToText(imageId)}`} label="Delete Image" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { onDelete(imageId) }} />
        : undefined}
    />
  )
  //#endregion
}
