import { cn } from '@app/utilities/cn'
import { initialsOf } from '@app/utilities/format'

export interface AvatarProps {
  name: string
  src?: string
  size?: 'sm' | 'md' | 'lg' | 'xl'
  className?: string
}

const SIZE = { sm: 'size-8 text-xs', md: 'size-10 text-sm', lg: 'size-14 text-lg', xl: 'size-28 text-3xl' }

export function Avatar({ name, src, size = 'md', className }: AvatarProps) {
  return src ? (
    <img src={src} alt={name} className={cn('shrink-0 rounded-full object-cover', SIZE[size], className)} />
  ) : (
    <span role="img" aria-label={name} className={cn('inline-flex shrink-0 items-center justify-center rounded-full bg-primary-100 font-semibold text-primary-700 dark:bg-primary-900 dark:text-primary-200', SIZE[size], className)}>
      {initialsOf(name)}
    </span>
  )
}
