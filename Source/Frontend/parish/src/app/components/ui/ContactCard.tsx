import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'
import { Avatar } from './Avatar'

/** One contact line of a `ContactCard`: an icon and its text (a phone, an e-mail, an address, a meeting time). */
export interface ContactCardLine {
  /** Stable key and id of the line (`txtStaffEmail12`). */
  id: string
  icon: ReactNode
  text: ReactNode
}

export interface ContactCardProps {
  /** Id of the card (`crdStaff12`). */
  id: string
  title: string
  /** The person or family shown as initials in a round avatar; ignored when `icon` is given. */
  avatarName?: string
  /** An icon on a rounded tile instead of the avatar (a ministry, a group). */
  icon?: ReactNode
  /** Colour of the icon tile. */
  iconTone?: 'primary' | 'gold'
  /** A small badge after the title ("You", "Inactive"). */
  badge?: ReactNode
  /** The role or kind under the title, in the brand colour. */
  subtitle?: string
  /** A short description under the subtitle (muted). */
  description?: string
  /** The contact lines; none shows `emptyText`. */
  lines?: readonly ContactCardLine[]
  /** Shown instead of the lines when there are none ("Contact details not shared"). */
  emptyText?: string
  /** A quiet note under the lines ("12 members"). */
  meta?: string
  /** Buttons at the foot of the card. */
  actions?: ReactNode
  /** Draws the card with the brand outline (the signed-in user's own entry). */
  highlighted?: boolean
}

const TILE = {
  primary: 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-300',
  gold: 'bg-gold-400/20 text-gold-700 dark:bg-gold-500/20 dark:text-gold-400',
} as const

/**
 * A directory entry: an avatar (or an icon tile), the name with an optional badge, the role in the brand colour, a short description, contact lines with
 * their icons, a quiet note and the actions at the foot. Cards of one list sit in a `Grid` and keep the same height per row.
 */
export function ContactCard({ id, title, avatarName, icon, iconTone = 'primary', badge, subtitle, description, lines, emptyText, meta, actions, highlighted }: ContactCardProps) {
  return (
    <article id={id} className={cn('flex h-full flex-col gap-3 rounded-xl border bg-surface p-4 shadow-card dark:bg-surface-raised', highlighted ? 'border-primary-300 ring-1 ring-primary-300 dark:border-primary-700 dark:ring-primary-700' : 'border-line')}>
      <div className="flex min-w-0 items-start gap-3">
        {icon ? (
          <span className={cn('flex size-11 shrink-0 items-center justify-center rounded-xl', TILE[iconTone])} aria-hidden>{icon}</span>
        ) : (
          <Avatar name={avatarName ?? title} size="md" />
        )}
        <div className="min-w-0 flex-1">
          <h3 className="flex flex-wrap items-center gap-2 text-base leading-6 font-semibold text-fg">
            <span className="min-w-0 break-words">{title}</span>
            {badge}
          </h3>
          {subtitle && <p className="text-sm font-semibold text-primary-700 dark:text-primary-300">{subtitle}</p>}
          {description && <p className="mt-0.5 text-sm text-fg-muted">{description}</p>}
        </div>
      </div>
      {(lines?.length ?? 0) > 0 ? (
        <ul className="flex flex-col gap-1.5 text-sm text-fg">
          {lines?.map((line) => (
            <li key={line.id} id={line.id} className="flex min-w-0 items-center gap-2">
              <span className="flex size-4 shrink-0 items-center justify-center text-fg-subtle" aria-hidden>{line.icon}</span>
              <span className="min-w-0 break-words">{line.text}</span>
            </li>
          ))}
        </ul>
      ) : (
        emptyText && <p className="text-sm text-fg-subtle">{emptyText}</p>
      )}
      {meta && <p className="text-xs text-fg-subtle">{meta}</p>}
      {actions && <div className="mt-auto flex flex-wrap items-center gap-2 border-t border-line pt-3">{actions}</div>}
    </article>
  )
}
