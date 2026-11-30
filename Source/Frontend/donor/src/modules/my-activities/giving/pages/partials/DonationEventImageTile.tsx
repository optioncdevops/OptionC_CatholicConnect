import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { idToText } from '@app/utilities/valueConvert'
import { useDonationEventImage } from '../../hooks/useGiving'

interface DonationEventImageTileProps {
  eventId: number
  imageId: number
  /** The caption of the tile ("Image 1"). */
  caption: string
}

/** One image of the event of Make Donation: fetched through `EventDonor/GetImage` (it needs the token) and shown as an object URL, read only. */
export function DonationEventImageTile({ eventId, imageId, caption }: DonationEventImageTileProps) {
  //#region Hooks
  const image = useDonationEventImage(eventId, imageId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgDonationEventImage${idToText(imageId)}`} src={url} alt={caption} loading={image.isLoading} />
  //#endregion
}
