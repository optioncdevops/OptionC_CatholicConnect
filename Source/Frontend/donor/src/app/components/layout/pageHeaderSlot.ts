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

let filterSlot: HTMLElement | null = null
const filterListeners = new Set<() => void>()

/** The element under the title of the page's main table panel that takes the page's filter bar (null when the page has no table panel). Read with `useSyncExternalStore`. */
export const pageFilterSlot = {
  /** Subscribes to a change of the slot; returns the unsubscribe. */
  subscribe(listener: () => void): () => void {
    filterListeners.add(listener)
    return () => { filterListeners.delete(listener) }
  },
  /** The current slot element. */
  get(): HTMLElement | null {
    return filterSlot
  },
  /** Claims the slot for a table panel (the first panel wins; a panel inside a dialog never does). Pass null to release it. */
  set(element: HTMLElement | null): void {
    if (element === null || filterSlot === null) {
      if (element !== null && element.closest('[role="dialog"]')) return
      filterSlot = element
      filterListeners.forEach((listener) => { listener() })
    }
  },
}

/** Ref callback of the empty slot under the title in the page's main table panel: claims it for the filter bar while mounted (Donor, owner 2026-12-03: the filters sit inside the title card, as in diocese, parish and parish-acutis). */
export function claimFilterSlot(element: HTMLElement | null): () => void {
  pageFilterSlot.set(element)
  return () => { pageFilterSlot.set(null) }
}
