import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface PrayerPassageProps {
  id?: string
  /** `md` (default) is 17.5 px, for the prayer of the day and scripture; `sm` is 15.5 px, for a prayer inside a card. */
  size?: 'md' | 'sm'
  children?: ReactNode
}

/** Text of a prayer or of scripture: the serif face with a generous line height, so long prayers read quietly. */
export function PrayerPassage({ id, size = 'md', children }: PrayerPassageProps) {
  return <div id={id} className={cn('font-heading text-fg [&_p]:mb-3 [&_p:last-child]:mb-0', size === 'md' ? 'text-[1.09375rem] leading-[1.75]' : 'text-[0.96875rem] leading-[1.65]')}>{children}</div>
}
