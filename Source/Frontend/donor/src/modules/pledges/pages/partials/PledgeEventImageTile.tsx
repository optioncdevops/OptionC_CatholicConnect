import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { idToText } from '@app/utilities/valueConvert'
import { usePledgeEventImage } from '../../hooks/usePledges'

interface PledgeEventImageTileProps {
  eventId: number
  imageId: number
  /** The caption of the tile ("Image 1"). */
  caption: string
}

/** One image of the pledged event: fetched through `Event/GetImage` (it needs the token) and shown as an object URL, read only. */
export function PledgeEventImageTile({ eventId, imageId, caption }: PledgeEventImageTileProps) {
  //#region Hooks
  const image = usePledgeEventImage(eventId, imageId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgEventImage${idToText(imageId)}`} src={url} alt={caption} loading={image.isLoading} />
  //#endregion
}
