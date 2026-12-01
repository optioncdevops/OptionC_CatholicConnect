import type { ReactNode } from 'react'
import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useNewsBanner, useNewsImage } from '../hooks/useNews'

export interface NewsBannerTileProps {
  newsId: number
  name: string
}

/** The banner of a news item, read from the API with the token (an object URL while the page lives). */
export function NewsBannerTile({ newsId, name }: NewsBannerTileProps) {
  //#region Hooks
  const image = useNewsBanner(newsId, true)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgNewsBanner${String(newsId)}`} src={url} alt={name} loading={image.isLoading} aspect="banner" />
  //#endregion
}

export interface NewsGalleryTileProps {
  newsId: number
  fileId: number
  name: string
  actions?: ReactNode
}

/** One gallery image of a news item, read from the API with the token. */
export function NewsGalleryTile({ newsId, fileId, name, actions }: NewsGalleryTileProps) {
  //#region Hooks
  const image = useNewsImage(newsId, fileId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgNewsGallery${String(fileId)}`} src={url} alt={name} loading={image.isLoading} aspect="square" actions={actions} />
  //#endregion
}
