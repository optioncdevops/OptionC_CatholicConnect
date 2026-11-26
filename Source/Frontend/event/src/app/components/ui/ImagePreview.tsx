import type { ReactNode } from 'react'
import { ImageOff } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { Spinner } from './Spinner'

export interface ImagePreviewProps {
  /** Id of the tile (`imgBanner12`). */
  id?: string
  /** The image URL (an object URL of a blob the API sent, or a file chosen in the browser); left out while loading or when there is none. */
  src?: string
  /** Accessible name of the image, shown as the caption when none is given. */
  alt: string
  caption?: string
  /** Controls shown at the end of the caption line (a delete button). */
  actions?: ReactNode
  /** True while the image is being fetched: a spinner takes the place of the image. */
  loading?: boolean
  /** `banner` is wide (3:1), `square` is 1:1, `photo` is 4:3 (default). A banner fills the width it is given; a photo or a square logo stays at most 24rem or 20rem wide, so a wide card does not stretch it. */
  aspect?: 'banner' | 'square' | 'photo'
  /** `cover` fills the frame and crops the image (default, a tile); `contain` shows the whole image inside the frame (a full-size view). */
  fit?: 'cover' | 'contain'
  /** `sm` is a thumbnail (about 5 rem wide), for a logo drawn beside its upload control. */
  size?: 'sm'
  className?: string
}

const ASPECT = { banner: 'aspect-[3/1]', square: 'aspect-square', photo: 'aspect-[4/3]' }
const FIT = { cover: 'object-cover', contain: 'object-contain' }
const WIDTH = { banner: 'w-full', square: 'w-full max-w-xs', photo: 'w-full max-w-sm' }

/** A framed image with a caption line: a banner, a photo or a logo the page received from the API or the user chose. Without a source it shows a placeholder. */
export function ImagePreview({ id, src, alt, caption, actions, loading, aspect = 'photo', fit = 'cover', size, className }: ImagePreviewProps) {
  return (
    <figure id={id} className={cn('flex flex-col overflow-hidden rounded-xl border border-line bg-surface', size === 'sm' ? 'w-20' : WIDTH[aspect], className)}>
      <div className={cn('flex items-center justify-center overflow-hidden bg-surface-muted', ASPECT[aspect])}>
        {loading ? <Spinner /> : src ? <img src={src} alt={alt} className={cn('size-full', FIT[fit])} /> : <ImageOff className="size-8 text-fg-subtle" aria-label={alt} />}
      </div>
      {(caption !== '' || actions) && (
        <figcaption className="flex items-center gap-2 px-3 py-2">
          <span className="min-w-0 flex-1 truncate text-sm text-fg">{caption ?? alt}</span>
          {actions}
        </figcaption>
      )}
    </figure>
  )
}
