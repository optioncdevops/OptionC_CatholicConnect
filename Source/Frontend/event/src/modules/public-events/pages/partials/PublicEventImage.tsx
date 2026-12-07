import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { usePublicEventFile } from '../../hooks/usePublicEvents'
import type { PublicFileKind } from '../../types/PublicEvent.types'

export interface PublicEventImageProps {
  /** Id of the tile (`imgEventBanner`). */
  id: string
  eventId: number
  kind: PublicFileKind
  /** The image, speaker, sponsor or photo id (not read for the organizer logo). */
  fileId: number
  alt: string
  aspect?: 'banner' | 'square' | 'photo'
  fit?: 'cover' | 'contain'
  /** `sm` is a thumbnail (about 5 rem wide), for a logo drawn in a banner. */
  size?: 'sm'
  /** False leaves out the caption line under the picture (a logo in a banner needs no caption); the default shows the name. */
  showCaption?: boolean
}

/** A public image of an event, fetched from `PublicEvent/GetEventFile` and shown in a frame; a missing image shows the placeholder. */
export function PublicEventImage({ id, eventId, kind, fileId, alt, aspect, fit, size, showCaption = true }: PublicEventImageProps) {
  //#region Hooks
  const file = usePublicEventFile(eventId, kind, fileId)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return <ImagePreview id={id} src={url} alt={alt} caption={showCaption ? alt : ''} loading={file.isLoading} aspect={aspect} fit={fit} size={size} />
  //#endregion
}
