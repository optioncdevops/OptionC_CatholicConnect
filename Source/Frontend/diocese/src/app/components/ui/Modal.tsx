import { useCallback, useId, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { X } from '@app/components/icons/fontAwesome'
import { useDialogFocus } from '@app/hooks/useDialogFocus'
import { cn } from '@app/utilities/cn'
import { inActionOrder } from './actionOrder'
import { IconButton } from './IconButton'

export interface ModalProps {
  /** Id of the dialog (`dlgDeleteUser`); the close button gets `{id}Close`. */
  id?: string
  open: boolean
  onClose: () => void
  title: string
  description?: string
  /** An icon on a soft tile before the title (what the dialog is about). */
  icon?: ReactNode
  /** A small element after the title (a `Badge`). */
  badge?: ReactNode
  /** Controls before the Close button, at the end of the header (a width toggle); the Close button stays last. */
  headerActions?: ReactNode
  size?: 'sm' | 'md' | 'lg' | 'xl' | '2xl'
  /** Buttons at the bottom right. */
  footer?: ReactNode
  /** Where the panel sits: a centred dialog or a side drawer. */
  placement?: 'center' | 'right'
  children?: ReactNode
}

const WIDTH = { sm: 'max-w-sm', md: 'max-w-lg', lg: 'max-w-2xl', xl: 'max-w-4xl', '2xl': 'max-w-6xl' }
/** The width of a drawer: a slim one by default, wide ones (about half of a desktop screen) for a comparison. */
const DRAWER_WIDTH = { sm: 'max-w-md', md: 'max-w-md', lg: 'max-w-2xl', xl: 'max-w-4xl', '2xl': 'max-w-6xl' }

/**
 * Accessible modal: portal, scroll lock, focus move, focus trap and focus return. It closes only through its Close button or the Cancel button of its footer (owner instruction 2026-11-16):
 * a press on the backdrop or the Escape key does not close it but gives the panel a short highlight (a ring that flashes and a small swell), so the
 * person sees it is waiting for an answer and a half-filled form is never lost by a stray click. `placement="right"` makes it a drawer.
 */
export function Modal({ id, open, onClose, title, description, badge, headerActions, icon, size = 'md', footer, placement = 'center', children }: ModalProps) {
  const titleId = useId()
  const descriptionId = useId()
  const panelRef = useRef<HTMLDivElement>(null)
  const bodyRef = useRef<HTMLDivElement>(null)
  const footerRef = useRef<HTMLElement>(null)

  /** The highlight of a press outside the panel: the ring and, unless the person asked for less motion, a small swell. */
  const highlight = useCallback(() => {
    const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    const ring = (width: number) => `0 0 0 ${String(width)}px color-mix(in srgb, var(--ring) 55%, transparent)`
    panelRef.current?.animate(
      [
        { boxShadow: ring(0), transform: 'scale(1)' },
        { boxShadow: ring(5), transform: calm ? 'scale(1)' : 'scale(1.02)', offset: 0.35 },
        { boxShadow: ring(0), transform: 'scale(1)' },
      ],
      { duration: 380, easing: 'cubic-bezier(0.2, 0, 0, 1)' },
    )
  }, [])

  /** Focus goes to the first field of the body (never the Close button first), stays inside the panel, and returns to the trigger on close; only the top-most modal traps. */
  useDialogFocus(open, panelRef, { initialRef: [bodyRef, footerRef], onEscape: highlight })

  if (!open) return null
  const drawer = placement === 'right'

  return createPortal(
    <div className={cn('fixed inset-0 z-50 flex', drawer ? 'justify-end' : 'items-center justify-center p-4')}>
      <div className="absolute inset-0 animate-fade-in bg-black/50 backdrop-blur-[2px]" onClick={highlight} aria-hidden />
      <div
        ref={panelRef}
        id={id}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        aria-describedby={description ? descriptionId : undefined}
        tabIndex={-1}
        className={cn(
          'relative flex max-h-full w-full flex-col bg-surface-raised shadow-pop outline-none',
          drawer ? cn('h-full animate-slide-in border-l border-line', DRAWER_WIDTH[size]) : cn('animate-pop-in rounded-2xl border border-line', WIDTH[size]),
        )}
      >
        <header className="flex items-start justify-between gap-3 border-b border-line px-5 py-4">
          <div className="flex min-w-0 items-start gap-3">
            {icon ? <span className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-primary-50 text-base text-primary-700 ring-1 ring-primary-100 dark:bg-primary-950 dark:text-primary-300 dark:ring-primary-900" aria-hidden>{icon}</span> : null}
            <div className="min-w-0">
              {badge ? <div className="flex flex-wrap items-center gap-2"><h2 id={titleId} className="text-lg font-semibold text-fg">{title}</h2>{badge}</div> : <h2 id={titleId} className="text-lg font-semibold text-fg">{title}</h2>}
              {description && <p id={descriptionId} className="mt-0.5 text-sm text-fg-muted">{description}</p>}
            </div>
          </div>
          <div className="flex shrink-0 items-center gap-1">
            {headerActions}
            <IconButton id={id ? `${id}Close` : undefined} label="Close" size="sm" icon={<X className="size-4" />} onClick={onClose} />
          </div>
        </header>
        <div ref={bodyRef} className="min-h-0 flex-1 overflow-y-auto p-5">{children}</div>
        {footer && <footer ref={footerRef} className="flex flex-wrap items-center justify-end gap-2 border-t border-line px-5 py-3">{typeof footer === 'string' ? footer : inActionOrder(footer)}</footer>}
      </div>
    </div>,
    document.body,
  )
}
