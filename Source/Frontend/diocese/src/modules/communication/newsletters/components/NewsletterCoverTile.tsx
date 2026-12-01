import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useNewsletterCover } from '../hooks/useNewsletter'

export interface NewsletterCoverTileProps {
  newsletterId: number
  name: string
  /** `photo` on the form and the view (default), `square` in the Current Issues strip. */
  aspect?: 'photo' | 'square'
}

/** The cover of a newsletter, read from the API with the token (an object URL while the page lives). */
export function NewsletterCoverTile({ newsletterId, name, aspect = 'photo' }: NewsletterCoverTileProps) {
  //#region Hooks
  const image = useNewsletterCover(newsletterId, true)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgNewsletterCover${String(newsletterId)}`} src={url} alt={name} loading={image.isLoading} aspect={aspect} fit="contain" />
  //#endregion
}
