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
      // On an event page the title band always sits under the event tabs (the one place on every tab), never inside a form panel.
      if (element !== null && eventHeaderSlot.get() !== null) return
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

let eventSlot: HTMLElement | null = null
const eventListeners = new Set<() => void>()

/** The empty element under the tabs of an event page (`EventHeaderSlot`) that takes the page title band when the page has no form panel. Read with `useSyncExternalStore`. */
export const eventHeaderSlot = {
  /** Subscribes to a change of the slot; returns the unsubscribe. */
  subscribe(listener: () => void): () => void {
    eventListeners.add(listener)
    return () => { eventListeners.delete(listener) }
  },
  /** The current slot element. */
  get(): HTMLElement | null {
    return eventSlot
  },
  /** Claims the slot (the first one wins); pass null to release it. */
  set(element: HTMLElement | null): void {
    if (element === null || eventSlot === null) {
      eventSlot = element
      eventListeners.forEach((listener) => { listener() })
    }
  },
}

/** Ref callback of the empty element under the event tabs: claims it for the page title band while mounted and releases it when the tabs go away. */
export function claimEventHeaderSlot(element: HTMLElement | null): () => void {
  eventHeaderSlot.set(element)
  return () => { eventHeaderSlot.set(null) }
}
