import { Avatar } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useEventImage } from '../../hooks/useEventFiles'

export interface EventCoverThumbProps {
  eventId: number
  /** The id of the cover image; the thumbnail shows the initials of the event name when there is none. */
  imageId: number | null
  eventName: string
}

/** The picture of an event row: its cover image from the API (fetched as a blob, the image needs the bearer token), else the initials of the name. */
export function EventCoverThumb({ eventId, imageId, eventName }: EventCoverThumbProps) {
  return imageId === null ? <Avatar name={eventName} size="sm" /> : <CoverImage eventId={eventId} imageId={imageId} eventName={eventName} />
}

/** The image part, mounted only when the event has a cover image (a hook cannot be called conditionally). */
function CoverImage({ eventId, imageId, eventName }: { eventId: number; imageId: number; eventName: string }) {
  //#region Hooks
  const file = useEventImage(eventId, imageId)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return <Avatar name={eventName} src={url} size="sm" />
  //#endregion
}