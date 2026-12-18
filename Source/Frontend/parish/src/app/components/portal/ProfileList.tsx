import type { ReactNode } from 'react'
import { Avatar } from '@app/components/ui'
import { cn } from '@app/utilities/cn'

/** One person of a profile list. */
export interface ProfileItem {
  id: string
  name: string
  /** The photo as an image source; the initials show when there is none. */
  imageSrc?: string
  /** The designation, a muted line under the name. */
  designation?: string
  /** A contact line (the e-mail), with its icon. */
  contact?: string
  contactIcon?: ReactNode
  /** The lead person (the parish priest): a larger avatar and name. */
  lead?: boolean
}

/**
 * People as an editorial list, no boxes: an avatar (photo or neutral initials), the name semibold, the designation muted and the contact line with a small icon. The lead person is set larger; the others follow in the same order at a calmer size,
 * separated by whitespace only. A long e-mail address folds inside its line, and any number of people stack gracefully.
 */
export function ProfileList({ id, items }: { id: string; items: readonly ProfileItem[] }) {
  return (
    <ul id={id} className="flex flex-col gap-5">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`} className="flex min-w-0 items-center gap-3.5">
          <Avatar name={item.name} src={item.imageSrc} size="lg" className={cn('bg-surface-muted! text-fg-muted! ring-1 ring-line', item.lead ? 'size-16 text-xl' : 'size-12 text-base')} />
          <div className="flex min-w-0 flex-col">
            <p className={cn('leading-6 font-semibold break-words text-fg', item.lead ? 'text-lg' : 'text-[0.9375rem]')}>{item.name}</p>
            {item.designation ? <p className="text-[0.8125rem] leading-5 text-fg-muted">{item.designation}</p> : null}
            {item.contact ? <p className="mt-0.5 flex items-start gap-1.5 text-[0.8125rem] leading-5 text-fg-muted">{item.contactIcon ? <span className="mt-0.5 shrink-0 text-fg-subtle" aria-hidden>{item.contactIcon}</span> : null}<span className="min-w-0 [overflow-wrap:anywhere]">{item.contact}</span></p> : null}
          </div>
        </li>
      ))}
    </ul>
  )
}
