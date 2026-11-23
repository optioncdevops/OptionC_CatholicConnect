/** Id of the empty slot at the right of the `PageHeader` band; the required-field note of a form page is drawn into it (`FormRequiredNote`). */
export const PAGE_HEADER_NOTE_SLOT_ID = 'slotPageHeaderNote'

let slot: HTMLElement | null = null
const listeners = new Set<() => void>()

/** The element at the top of the page's one form panel that takes the page title (null when the page has no form panel). Read with `useSyncExternalStore`. */
export const pageTitleSlot = {
  /** Subscribes to a change of the slot; returns the unsubscribe. */
  subscribe(listener: () => void): () => void {
    listeners.add(listener)
    return () => { listeners.delete(listener) }
  },
  /** The current slot element. */
  get(): HTMLElement | null {
    return slot
  },
  /** Claims the slot for a form panel (the first panel wins; a panel inside a dialog never does). Pass null to release it. */
  set(element: HTMLElement | null): void {
    if (element === null || slot === null) {
      if (element !== null && element.closest('[role="dialog"]')) return
      slot = element
      listeners.forEach((listener) => { listener() })
    }
  },
}

/** Ref callback of the empty slot at the top of a page's main panel (the form panel, the table card): claims it for the page title while mounted and releases it when the panel goes away. */
export function claimTitleSlot(element: HTMLElement | null): () => void {
  pageTitleSlot.set(element)
  return () => { pageTitleSlot.set(null) }
}
