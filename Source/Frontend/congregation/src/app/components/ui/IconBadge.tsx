import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export type IconBadgeTone = 'primary' | 'info' | 'success' | 'warning' | 'danger' | 'gold'
export type IconBadgeSize = 'sm' | 'md' | 'lg' | 'xl'

/** Soft tints (the same colour pairs as `Badge`): a light tile with a darker glyph, a dark tile with a lighter glyph. */
const SOFT: Record<IconBadgeTone, string> = {
  primary: 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-200',
  info: 'bg-info-50 text-info-700 dark:bg-info-700/20 dark:text-info-400',
  success: 'bg-success-50 text-success-700 dark:bg-success-700/20 dark:text-success-400',
  warning: 'bg-warning-50 text-warning-700 dark:bg-warning-700/20 dark:text-warning-400',
  danger: 'bg-danger-50 text-danger-700 dark:bg-danger-700/20 dark:text-danger-400',
  gold: 'bg-gold-400/15 text-gold-700 dark:text-gold-400',
}

/** Tile size and the size of the glyph inside it. */
const SIZE: Record<IconBadgeSize, string> = {
  sm: 'size-8 [&>svg]:size-4',
  md: 'size-10 [&>svg]:size-5',
  lg: 'size-12 [&>svg]:size-6',
  xl: 'size-16 [&>svg]:size-8',
}

export interface IconBadgeProps {
  /** The glyph (`<Icon as={Sparkles} />`); decorative, so it is hidden from a screen reader. */
  icon: ReactNode
  size?: IconBadgeSize
  /** `soft` (default): a light tile tinted with `tone`. `gradient`: the brand gradient with a white glyph and a soft ring, for a mark or an avatar. */
  variant?: 'soft' | 'gradient'
  /** The tint of a `soft` badge; a `gradient` badge is always the brand colour. */
  tone?: IconBadgeTone
  /** `rounded` (default) is a rounded square, `circle` a round avatar. */
  shape?: 'rounded' | 'circle'
}

/** A glyph on a tile: a tinted square for a list or a card, or a gradient circle for an avatar or a logo. */
export function IconBadge({ icon, size = 'md', variant = 'soft', tone = 'primary', shape = 'rounded' }: IconBadgeProps) {
  return (
    <span
      aria-hidden
      className={cn(
        'flex shrink-0 items-center justify-center',
        SIZE[size],
        shape === 'circle' ? 'rounded-full' : 'rounded-xl',
        variant === 'gradient' ? 'bg-gradient-to-br from-primary-500 to-primary-700 text-white shadow-card ring-4 ring-primary-100/70 dark:ring-primary-900/40' : SOFT[tone],
      )}
    >
      {icon}
    </span>
  )
}
