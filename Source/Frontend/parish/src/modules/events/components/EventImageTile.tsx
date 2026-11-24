import type { ReactNode } from 'react'
import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useEventBanner, useEventImage } from '../hooks/useEvents'

export interface EventBannerTileProps {
  eventId: number
  name: string
}

/** The banner of an event, read from the API with the token (an object URL while the page lives). */
export function EventBannerTile({ eventId, name }: EventBannerTileProps) {
  //#region Hooks
  const image = useEventBanner(eventId, true)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgEventBanner${String(eventId)}`} src={url} alt={name} loading={image.isLoading} aspect="banner" />
  //#endregion
}

export interface EventGalleryTileProps {
  eventId: number
  fileId: number
  name: string
  /** `square` for a gallery image (default), `photo` for an image flyer. */
  aspect?: 'square' | 'photo'
  actions?: ReactNode
}

/** One gallery image or an image flyer of an event, read from the API with the token. */
export function EventGalleryTile({ eventId, fileId, name, aspect = 'square', actions }: EventGalleryTileProps) {
  //#region Hooks
  const image = useEventImage(eventId, fileId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgEventFile${String(fileId)}`} src={url} alt={name} loading={image.isLoading} aspect={aspect} actions={actions} />
  //#endregion
}
