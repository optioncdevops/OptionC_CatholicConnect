import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { usePostImage } from '../../hooks/usePosts'
import type { PostKind } from '../../types/Post.types'

export interface PostImageProps {
  kind: PostKind
  postId: number
  name: string
}

/** The image of a blog post, read from the API (an object URL while the page lives). */
export function PostImage({ kind, postId, name }: PostImageProps) {
  //#region Hooks
  const image = usePostImage(kind, postId, true)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgPost${String(postId)}`} src={url} alt={name} loading={image.isLoading} aspect="banner" />
  //#endregion
}