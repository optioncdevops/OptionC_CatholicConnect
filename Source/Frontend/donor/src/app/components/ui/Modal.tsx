import { createContext, useCallback, useContext, useId, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { X } from '@app/components/icons/fontAwesome'
import { useDialogFocus } from '@app/hooks/useDialogFocus'
import { cn } from '@app/utilities/cn'
import { inActionOrder } from './actionOrder'
import { IconButton } from './IconButton'

/** True while a component is rendered inside a modal, for shared form layout adjustments (the Save and Cancel row of a form drawn as the dialog's footer band). */
const ModalLayoutContext = createContext(false)

/** Whether the current component is rendered within a modal dialog. */
export const useModalLayout = () => useContext(ModalLayoutContext)

/** The classes that make a form's inline Save and Cancel row, the last thing in a dialog's body, look like the dialog's footer band (the body's padding is 24 px across and 20 px at the bottom). */
export const MODAL_ACTION_BAND = 'justify-center -mx-6 -mb-5 mt-2 border-t border-line-strong bg-surface-muted/60 px-6 py-2 dark:bg-surface'

export interface ModalProps {
  /** Id of the dialog (`dlgDeleteUser`); the close button gets `{id}Close`. */
  id?: string
  open: boolean
  onClose: () => void
  title: string
  description?: string
  /** A small element after the title (a `Badge`). */
  badge?: ReactNode
  /** Controls before the Close button, at the end of the header (a width toggle); the Close button stays last. */
  headerActions?: ReactNode
  /** An outline icon on a soft tile before the title (what the dialog is about). */
  icon?: ReactNode
  size?: 'sm' | 'md' | 'lg' | 'xl' | '2xl' | 'full'
  /** Buttons at the bottom, centred (rule F-21): the secondary action (Cancel) first, the primary action last. A page writes the primary first; `inActionOrder` puts them in the display order. */
  footer?: ReactNode
  /** Where the panel sits: a centred dialog or a side drawer. */
  placement?: 'center' | 'right'
  children?: ReactNode
}

const WIDTH = { sm: 'max-w-sm', md: 'max-w-lg', lg: 'max-w-2xl', xl: 'max-w-4xl', '2xl': 'max-w-6xl', full: 'max-w-[calc(100vw-2rem)]' }
/** The width of a drawer: a slim one by default, wide ones (about half of a desktop screen) for a comparison. */
const DRAWER_WIDTH = { sm: 'max-w-md', md: 'max-w-md', lg: 'max-w-2xl', xl: 'max-w-4xl', '2xl': 'max-w-6xl', full: 'max-w-[calc(100vw-2rem)]' }

/**
 * Accessible modal: portal, scroll lock, focus move, focus trap and focus return. It closes only through its Close button or the Cancel button of its footer (owner instruction 2026-11-16):
 * a press on the backdrop or the Escape key does not close it but gives the panel a short highlight (a ring that flashes and a small swell), so the
 * person sees it is waiting for an answer and a half-filled form is never lost by a stray click. `placement="right"` makes it a drawer.
 *
 * The look (aligned with the Event app, 2026-12-03): a soft blurred backdrop, a large radius and a deep, soft shadow; a slim header on a light tinted band with an optional icon tile, the title, one description line
 * and a bordered Close button; a body with room to breathe; and a slim footer on a quiet grey band with the buttons centred, the primary action first and Cancel last.
 */
export function Modal({ id, open, onClose, title, description, badge, headerActions, icon, size = 'md', footer, placement = 'center', children }: ModalProps) {
  const titleId = useId()
  const descriptionId = useId()
  const panelRef = useRef<HTMLDivElement>(null)
  const bodyRef = useRef<HTMLDivElement>(null)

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
  useDialogFocus(open, panelRef, { initialRef: bodyRef, onEscape: highlight })

  if (!open) return null
  const drawer = placement === 'right'

  return createPortal(
    <div className={cn('fixed inset-0 z-50 flex', drawer ? 'justify-end' : 'items-center justify-center p-4')}>
      <div className="absolute inset-0 animate-fade-in bg-slate-900/45 backdrop-blur-sm" onClick={highlight} aria-hidden />
      <div
        ref={panelRef}
        id={id}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        aria-describedby={description ? descriptionId : undefined}
        tabIndex={-1}
        className={cn(
          'relative flex max-h-full w-full flex-col overflow-hidden bg-surface-raised shadow-[0_24px_64px_-16px_rgb(16_24_40/0.45),0_4px_12px_rgb(16_24_40/0.08)] outline-none',
          drawer ? cn('h-full animate-slide-in border-l border-line', DRAWER_WIDTH[size]) : cn('animate-pop-in rounded-2xl border border-line', WIDTH[size]),
        )}
      >
        <header className="flex items-start justify-between gap-3 bg-surface-muted/70 px-5 py-2.5 dark:bg-surface">
          <div className="flex min-w-0 items-start gap-3">
            {icon ? <span className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-primary-50 text-base text-primary-700 ring-1 ring-primary-100 dark:bg-primary-950 dark:text-primary-300 dark:ring-primary-900" aria-hidden>{icon}</span> : null}
            <div className="min-w-0">
              {badge ? <div className="flex flex-wrap items-center gap-2"><h2 id={titleId} className="font-sans text-lg leading-6 font-semibold tracking-tight text-fg">{title}</h2>{badge}</div> : <h2 id={titleId} className="font-sans text-lg leading-6 font-semibold tracking-tight text-fg">{title}</h2>}
              {description && <p id={descriptionId} className="text-sm leading-5 text-fg-muted">{description}</p>}
            </div>
          </div>
          <div className="flex shrink-0 items-center gap-1">
            {headerActions}
            <IconButton id={id ? `${id}Close` : undefined} label="Close" size="sm" icon={<X className="size-4" />} onClick={onClose} className="border border-line bg-surface hover:border-primary-200 hover:bg-primary-50 dark:hover:border-primary-800 dark:hover:bg-primary-950" />
          </div>
        </header>
        {/* Only the body is "inside a modal" for the form layout: a `FormActions` passed as `footer` is already on the footer band and stays plain. */}
        <div ref={bodyRef} className="min-h-0 flex-1 overflow-y-auto border-t border-line-strong px-6 py-5"><ModalLayoutContext.Provider value>{children}</ModalLayoutContext.Provider></div>
        {footer && <footer className="flex flex-wrap items-center justify-center gap-2 border-t border-line-strong bg-surface-muted/60 px-6 py-2 dark:bg-surface [&_[data-variant=outline]]:border-line [&_[data-variant=outline]]:hover:border-primary-200 [&_[data-variant=outline]]:hover:bg-primary-50 dark:[&_[data-variant=outline]]:hover:border-primary-800 dark:[&_[data-variant=outline]]:hover:bg-primary-950">{typeof footer === 'string' ? footer : inActionOrder(footer)}</footer>}
      </div>
    </div>,
    document.body,
  )
}
