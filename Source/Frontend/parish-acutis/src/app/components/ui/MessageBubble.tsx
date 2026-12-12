import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export type MessageBubbleSide = 'start' | 'end'
export type MessageBubbleTone = 'default' | 'notice'

const SIDE: Record<MessageBubbleSide, { row: string; bubble: Record<MessageBubbleTone, string> }> = {
  end: {
    row: 'items-end',
    bubble: { default: 'rounded-br-sm bg-primary-600 text-white', notice: 'rounded-br-sm border border-warning-500/40 bg-warning-50 text-warning-700 dark:bg-warning-700/15 dark:text-warning-400' },
  },
  start: {
    row: 'items-start',
    bubble: { default: 'rounded-bl-sm border border-line bg-surface-muted text-fg', notice: 'rounded-bl-sm border border-warning-500/40 bg-warning-50 text-warning-700 dark:bg-warning-700/15 dark:text-warning-400' },
  },
}

export interface MessageBubbleProps {
  /** Id of the bubble (`msgAIChat12`). */
  id?: string
  /** `end` is the person's own message (right, brand fill); `start` is the other side (left, soft fill). */
  side?: MessageBubbleSide
  /** `notice` marks a message that is not an ordinary answer (a refusal, a limit): a warning tint. */
  tone?: MessageBubbleTone
  /** Who wrote it, in small type above the bubble. */
  author?: string
  /** The time, already formatted, in small type under the bubble. */
  timestamp?: string
  /** The message is on its way (not confirmed yet): drawn faded. */
  pending?: boolean
  /** The message. Text is drawn as text, never as HTML, and its line breaks are kept. */
  children?: ReactNode
}

/** One message of a conversation: a rounded bubble on the left or the right with an optional author and time. Plain text only (React escapes it); long words wrap inside the bubble. */
export function MessageBubble({ id, side = 'start', tone = 'default', author, timestamp, pending, children }: MessageBubbleProps) {
  const { row, bubble } = SIDE[side]
  return (
    <div id={id} className={cn('flex min-w-0 flex-col gap-1', row, pending && 'opacity-60')}>
      {author && <span className="text-xs font-medium text-fg-muted">{author}</span>}
      <div className={cn('max-w-[85%] rounded-2xl px-3.5 py-2 text-sm whitespace-pre-wrap [overflow-wrap:anywhere]', bubble[tone])}>{children}</div>
      {timestamp && <span className="text-xs text-fg-subtle">{timestamp}</span>}
    </div>
  )
}
