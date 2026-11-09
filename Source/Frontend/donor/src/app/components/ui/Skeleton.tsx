import { cn } from '@app/utilities/cn'

const HEIGHT = { sm: 'h-4', md: 'h-8', lg: 'h-32' }
const WIDTH = { sm: 'w-24', md: 'w-40', full: 'w-full' }

/** A pulsing placeholder. Pages size it with the presets; shared components may add a `className`. */
export function Skeleton({ height = 'sm', width = 'full', className }: { height?: keyof typeof HEIGHT; width?: keyof typeof WIDTH; className?: string }) {
  return <span aria-hidden className={cn('block animate-shimmer rounded-md bg-surface-muted', HEIGHT[height], WIDTH[width], className)} />
}
