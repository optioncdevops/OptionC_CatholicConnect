import type { ReactNode } from 'react'
import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useConnectCardBackground, useConnectCardImage } from '../../hooks/useConnectCards'

export interface BackgroundTileProps {
  cardId: number
  name: string
}

/** The background image of a card, read from the API (an object URL while the page lives). */
export function BackgroundTile({ cardId, name }: BackgroundTileProps) {
  //#region Hooks
  const image = useConnectCardBackground(cardId, true)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgCardBackground${String(cardId)}`} src={url} alt={name} loading={image.isLoading} aspect="banner" />
  //#endregion
}

export interface GalleryTileProps {
  cardId: number
  imageId: number
  name: string
  actions?: ReactNode
}

/** One gallery image of a card, read from the API. */
export function GalleryTile({ cardId, imageId, name, actions }: GalleryTileProps) {
  //#region Hooks
  const image = useConnectCardImage(cardId, imageId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgGallery${String(imageId)}`} src={url} alt={name} loading={image.isLoading} aspect="square" actions={actions} />
  //#endregion
}