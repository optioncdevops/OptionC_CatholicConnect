import { CircleCheck, CircleX, Info, TriangleAlert, X } from '@app/components/icons/fontAwesome'
import { toast } from 'sonner'
import { cn } from '@app/utilities/cn'

export type ToastType = 'success' | 'info' | 'warning' | 'error'

export interface ToastCardProps {
  /** The id sonner gave the toast (closing it needs it). */
  id: string | number
  type: ToastType
  /** The page title; a refused submit has none (blank hides the line). */
  title: string
  /** One line for each message (a refused submit lists every invalid field). */
  messages: readonly string[]
  /** How long the toast stays, in milliseconds: the timeline at the bottom runs down over exactly this time. */
  duration: number
}

const TONE: Record<ToastType, string> = {
  success: 'bg-success-700 text-white',
  info: 'bg-info-600 text-white',
  warning: 'bg-warning-700 text-white',
  error: 'bg-danger-600 text-white',
}

const GLYPH = { success: CircleCheck, info: Info, warning: TriangleAlert, error: CircleX }

/**
 * The toast card (drawn through `toast.custom`): a coloured card with the page title, each message on its own line, a close button and a
 * timeline along the bottom edge that runs down for the life of the toast, so the person sees when it will go. The timeline pauses while
 * the pointer is on the card, as the toast timer does.
 */
export function ToastCard({ id, type, title, messages, duration }: ToastCardProps) {
  const Glyph = GLYPH[type]
  return (
    <div role={type === 'error' ? 'alert' : 'status'} className={cn('toast-card relative w-full overflow-hidden rounded-xl shadow-pop sm:w-[356px]', TONE[type])}>
      <div className="flex items-start gap-3 px-4 pt-3 pb-4">
        <Glyph className="mt-0.5 size-5 shrink-0" aria-hidden />
        <div className="min-w-0 flex-1">
          {title && <p className="text-xs font-bold tracking-wide uppercase">{title}</p>}
          <ul className="mt-1 space-y-0.5 text-sm font-medium">
            {messages.map((message, index) => <li key={`${String(index)}-${message}`}>{message}</li>)}
          </ul>
        </div>
        <button type="button" aria-label="Close Toast" onClick={() => { toast.dismiss(id) }} className="relative -mt-0.5 -mr-1 rounded-md p-1 before:absolute before:-inset-1 text-white transition-colors hover:bg-white/20 focus-visible:ring-2 focus-visible:ring-white focus-visible:outline-none">
          <X className="size-4" aria-hidden />
        </button>
      </div>
      <span aria-hidden className="toast-timeline absolute inset-x-0 bottom-0 h-1 origin-left bg-white/70" style={{ animationDuration: `${String(duration)}ms` }} />
    </div>
  )
}
