import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

const SIZE = { xs: 'size-3.5', sm: 'size-4', md: 'size-5', lg: 'size-6', xl: 'size-8' }

export interface IconProps {
  /** An icon component of the Font Awesome wrapper: `<Icon as={Plus} />`. */
  as: AppIconComponent
  size?: keyof typeof SIZE
  /** Set when the icon alone carries meaning; otherwise it is hidden from screen readers. */
  label?: string
  /** Fill the glyph with its own colour (a chosen state, such as a heart for an event in the wishlist). */
  filled?: boolean
  className?: string
}

/** The one way to draw an icon, so sizes stay on the same scale and pages never pass a class name. */
export function Icon({ as: Glyph, size = 'sm', label, filled = false, className }: IconProps) {
  return <Glyph className={cn(SIZE[size], filled && 'fill-current', className)} aria-hidden={label ? undefined : true} aria-label={label} role={label ? 'img' : undefined} />
}
