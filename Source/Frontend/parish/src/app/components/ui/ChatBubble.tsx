import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'
import { Avatar } from './Avatar'

/**
 * One message of a chat thread. `mine` puts it on the right in the primary colour with the tail at the bottom right; an incoming message sits on the left in a
 * muted bubble with the sender's avatar beside it. `meta` is the small line under the text (sender, time, read); `footer` holds extra content shown under the bubble, such as attachments.
 */
export function ChatBubble({ id, mine, name, meta, footer, children }: {
  id?: string
  mine: boolean
  /** The sender, for the avatar of an incoming message. */
  name: string
  meta?: ReactNode
  footer?: ReactNode
  children?: ReactNode
}) {
  return (
    <div id={id} className={cn('flex items-end gap-2', mine ? 'justify-end' : 'justify-start')}>
      {!mine && <Avatar name={name} size="sm" />}
      <div className={cn('flex max-w-[75%] flex-col gap-1', mine ? 'items-end' : 'items-start')}>
        <div
          className={cn(
            'rounded-2xl px-4 py-2.5 text-sm break-words whitespace-pre-wrap shadow-sm',
            mine ? 'rounded-br-md bg-primary-600 text-white' : 'rounded-bl-md bg-surface-muted text-fg',
          )}
        >
          {children}
        </div>
        {footer && <div className={cn('flex flex-wrap gap-1', mine ? 'justify-end' : 'justify-start')}>{footer}</div>}
        {meta && <span className="px-1 text-xs text-fg-subtle">{meta}</span>}
      </div>
    </div>
  )
}
