import { useEffect, useId, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { X } from '@app/components/icons/fontAwesome'
import { IconButton } from './IconButton'

export interface DockedPanelProps {
  /** Id of the panel (`pnlAIAssistant`); the close button gets `{id}Close`. */
  id?: string
  open: boolean
  onClose: () => void
  title: string
  description?: string
  /** An icon on a soft tile before the title (what the panel is about). */
  icon?: ReactNode
  /** A small element after the title (a `Badge`). */
  badge?: ReactNode
  /** Controls before the Close button, at the end of the header (a width toggle); the Close button stays last. */
  headerActions?: ReactNode
  /** A slim panel or a wide one. */
  size?: 'md' | 'lg'
  children?: ReactNode
}

/** The screen width from which the panel sits beside the page; below it the panel covers the page (a phone or a small tablet has no room for both). */
const DOCK_MIN_WIDTH = '(min-width: 1024px)'

/** The width of the panel on a screen that is at least `sm` wide; a screen narrower than that gets the whole width. */
const PANEL_WIDTH = { md: 'sm:w-[26rem]', lg: 'sm:w-[40rem]' }

/**
 * A side panel that stays beside the page instead of over it: there is no backdrop, no scroll lock and no focus trap, so the person keeps working in the page while the panel is open.
 * On a large screen the page makes room for it (the panel's width is added as padding on the right of the document, and follows the panel when its width changes);
 * on a smaller screen the panel covers the page. Unlike `Modal` it is not a dialog: it is a labelled complementary region that closes only through its Close button.
 */
export function DockedPanel({ id, open, onClose, title, description, icon, badge, headerActions, size = 'md', children }: DockedPanelProps) {
  const titleId = useId()
  const panelRef = useRef<HTMLElement>(null)

  /** Makes room for the panel on a large screen and gives the room back when it closes. */
  useEffect(() => {
    const panel = panelRef.current
    if (!open || !panel) return undefined
    const wide = window.matchMedia(DOCK_MIN_WIDTH)
    const makeRoom = () => { document.body.style.paddingRight = wide.matches ? `${String(panel.offsetWidth)}px` : '' }
    makeRoom()
    const observer = new ResizeObserver(makeRoom)
    observer.observe(panel)
    wide.addEventListener('change', makeRoom)
    return () => {
      observer.disconnect()
      wide.removeEventListener('change', makeRoom)
      document.body.style.paddingRight = ''
    }
  }, [open])

  if (!open) return null

  return createPortal(
    <aside
      ref={panelRef}
      id={id}
      aria-labelledby={titleId}
      className={`fixed inset-y-0 right-0 z-40 flex w-full animate-slide-in flex-col border-l border-line bg-surface-raised shadow-pop lg:max-w-[45vw] print:hidden ${PANEL_WIDTH[size]}`}
    >
      <header className="flex items-start justify-between gap-3 border-b border-line px-4 py-3">
        <div className="flex min-w-0 items-start gap-3">
          {icon ? <span className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-primary-50 text-base text-primary-700 ring-1 ring-primary-100 dark:bg-primary-950 dark:text-primary-300 dark:ring-primary-900" aria-hidden>{icon}</span> : null}
          <div className="min-w-0">
            <div className="flex flex-wrap items-center gap-2">
              <h2 id={titleId} className="text-lg font-semibold text-fg">{title}</h2>
              {badge}
            </div>
            {description && <p className="mt-0.5 text-sm text-fg-muted">{description}</p>}
          </div>
        </div>
        <div className="flex shrink-0 items-center gap-1">
          {headerActions}
          <IconButton id={id ? `${id}Close` : undefined} label="Close" size="sm" icon={<X className="size-4" />} onClick={onClose} />
        </div>
      </header>
      <div className="min-h-0 flex-1 overflow-y-auto p-4">{children}</div>
    </aside>,
    document.body,
  )
}
