import { useEffect, useRef, type RefObject } from 'react'

const FOCUSABLE = 'a[href],button:not([disabled]),input:not([disabled]):not([type="hidden"]),select:not([disabled]),textarea:not([disabled]),[tabindex]:not([tabindex="-1"])'

/** The open dialogs, the last one is on top; only the top-most one traps the Tab key and answers Escape. */
const stack: object[] = []
let inertCount = 0
let inertBefore: string | null = null
let lockBefore = ''

/** The focusable, visible controls of a container, in tab order. */
function focusables(container: HTMLElement): HTMLElement[] {
  return Array.from(container.querySelectorAll<HTMLElement>(FOCUSABLE)).filter((el) => el.getClientRects().length > 0)
}

/** Makes `#root` inert while a dialog (portaled to the body) is open; nested dialogs share one inert state. */
function holdPage(lockScroll: boolean) {
  const root = document.getElementById('root')
  if (inertCount === 0) {
    inertBefore = root?.getAttribute('inert') ?? null
    lockBefore = document.body.style.overflow
    root?.setAttribute('inert', '')
    if (lockScroll) document.body.style.overflow = 'hidden'
  }
  inertCount += 1
}

/** Releases the hold taken by `holdPage`. */
function releasePage() {
  inertCount -= 1
  if (inertCount > 0) return
  const root = document.getElementById('root')
  if (inertBefore === null) root?.removeAttribute('inert')
  else root?.setAttribute('inert', inertBefore)
  document.body.style.overflow = lockBefore
}

export interface DialogFocusOptions {
  /** Area searched for the first control to focus (the body of a modal); the whole panel when omitted. */
  initialRef?: RefObject<HTMLElement | null> | readonly RefObject<HTMLElement | null>[]
  /** Called on Escape when this dialog is the top-most one. */
  onEscape?: () => void
  /** Keep the page behind from scrolling while open. Default true. */
  lockScroll?: boolean
}

/**
 * Dialog focus management: on open it remembers the trigger, moves focus into the panel (the first control of `initialRef`, else of the panel, else the panel itself,
 * which needs `tabIndex={-1}`), traps Tab and Shift+Tab inside it, makes `#root` inert and locks the page scroll; on close it gives the focus back to the trigger.
 * The panel must be portaled outside `#root`. Only the top-most open dialog traps focus.
 */
export function useDialogFocus(active: boolean, panelRef: RefObject<HTMLElement | null>, options: DialogFocusOptions = {}) {
  const { initialRef, lockScroll = true } = options
  const escapeRef = useRef(options.onEscape)
  useEffect(() => { escapeRef.current = options.onEscape })

  useEffect(() => {
    if (!active) return
    const token = {}
    const trigger = document.activeElement instanceof HTMLElement ? document.activeElement : null
    stack.push(token)
    holdPage(lockScroll)

    const panel = panelRef.current
    if (panel) {
      const areas = initialRef === undefined ? [] : Array.isArray(initialRef) ? initialRef : [initialRef]
      const target = areas.map((area) => (area.current ? focusables(area.current)[0] : undefined)).find((el) => el !== undefined) ?? focusables(panel)[0] ?? panel
      target.focus()
    }

    const onKey = (e: KeyboardEvent) => {
      if (stack[stack.length - 1] !== token) return
      if (e.key === 'Escape') { escapeRef.current?.(); return }
      if (e.key !== 'Tab' || !panelRef.current) return
      const items = focusables(panelRef.current)
      const first = items[0]
      const last = items[items.length - 1]
      if (!first || !last) { e.preventDefault(); panelRef.current.focus(); return }
      const current = document.activeElement
      if (!panelRef.current.contains(current) || (e.shiftKey && (current === first || current === panelRef.current))) { e.preventDefault(); (e.shiftKey ? last : first).focus() }
      else if (!e.shiftKey && current === last) { e.preventDefault(); first.focus() }
    }
    document.addEventListener('keydown', onKey)

    return () => {
      document.removeEventListener('keydown', onKey)
      stack.splice(stack.indexOf(token), 1)
      releasePage()
      if (trigger && document.contains(trigger)) trigger.focus()
    }
  }, [active, panelRef, initialRef, lockScroll])
}
