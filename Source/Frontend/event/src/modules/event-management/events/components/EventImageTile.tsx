import type { ReactNode } from 'react'
import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useEventImage, useOrganizerLogo } from '../hooks/useEventFiles'
import type { EventImage } from '../types/Event.types'

export interface EventImageTileProps {
  eventId: number
  image: EventImage
  /** The delete button of the edit page; the view page passes none. */
  actions?: ReactNode
}

/** One stored cover image: its file from the API (an object URL while the page lives) with the stored name and the actions the page gives. */
export function EventImageTile({ eventId, image, actions }: EventImageTileProps) {
  //#region Hooks
  const file = useEventImage(eventId, image.id)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgEventImage${String(image.id)}`} src={url} alt={image.fileName} loading={file.isLoading} aspect="photo" actions={actions} />
  //#endregion
}

export interface OrganizerLogoTileProps {
  eventId: number
  /** The stored logo file name of the event; none when the event has no logo. */
  fileName: string | null
  /** The replace button of the edit page; the view page passes none. */
  actions?: ReactNode
  /** A small thumbnail, for the edit page where the logo sits beside its upload. */
  compact?: boolean
}

/** The organizer logo of the event: its file from the API, or a placeholder when the event has none. */
export function OrganizerLogoTile({ eventId, fileName, actions, compact }: OrganizerLogoTileProps) {
  //#region Hooks
  const file = useOrganizerLogo(eventId, fileName)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return <ImagePreview id="imgOrganizerLogo" src={url} alt={fileName ?? 'No Organizer Logo'} caption={fileName ?? 'No Organizer Logo'} loading={Boolean(fileName) && file.isLoading} aspect="square" size={compact ? 'sm' : undefined} actions={actions} />
  //#endregion
}
