import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { idToText } from '@app/utilities/valueConvert'
import { useDonorEventImage } from '../hooks/useDonorEvents'

interface DonorEventImageTileProps {
  eventId: number
  imageId: number
  /** The caption and accessible name of the tile. */
  caption: string
}

/** One image of an event a donor (or the read-only Admin) may see: fetched through `EventDonor/GetImage` (it needs the token) and shown as an object URL. */
export function DonorEventImageTile({ eventId, imageId, caption }: DonorEventImageTileProps) {
  //#region Hooks
  const image = useDonorEventImage(eventId, imageId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgDonorEvent${idToText(eventId)}Image${idToText(imageId)}`} src={url} alt={caption} loading={image.isLoading} />
  //#endregion
}
