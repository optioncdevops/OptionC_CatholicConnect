/** Id of the empty slot at the right of the `PageHeader` band; the required-field note of a form page is drawn into it (`FormRequiredNote`). */
export const PAGE_HEADER_NOTE_SLOT_ID = 'slotPageHeaderNote'

let slot: HTMLElement | null = null
const listeners = new Set<() => void>()
/** Every panel that offers to take the page title, in no particular order; the one highest on the page wins. */
const claims: HTMLElement[] = []

/** Picks the claimant that comes first in the document and tells the subscribers when it changes. */
function pickSlot(): void {
  const live = claims.filter((element) => element.isConnected)
  live.sort((a, b) => (a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1))
  const next = live[0] ?? null
  if (next !== slot) {
    slot = next
    listeners.forEach((listener) => { listener() })
  }
}

/** The element at the top of the page's main panel that takes the page title (null when the page has no such panel). Read with `useSyncExternalStore`. */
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
}

/**
 * Ref callback of the empty slot at the top of a page's main panel (a `PagePanel`, a form panel, a table card): offers it for the page title while mounted and withdraws it when the
 * panel goes away. Of all the panels that offer it, the one highest on the page takes the title, so a `PagePanel` holding the tabs keeps the title above the tabs even when the open
 * tab shows a table card below (owner, 2026-11-26). A panel inside a dialog never takes it.
 */
export function claimTitleSlot(element: HTMLElement | null): (() => void) | undefined {
  if (element === null || element.closest('[role="dialog"]')) return undefined
  claims.push(element)
  pickSlot()
  return () => {
    const index = claims.indexOf(element)
    if (index >= 0) claims.splice(index, 1)
    pickSlot()
  }
}

let filterSlot: HTMLElement | null = null
const filterListeners = new Set<() => void>()

/** The element under the title of the page's main table panel that takes the page's filter bar (null when the page has no table panel). Read with `useSyncExternalStore`. */
export const pageFilterSlot = {
  subscribe(listener: () => void): () => void {
    filterListeners.add(listener)
    return () => { filterListeners.delete(listener) }
  },
  get(): HTMLElement | null {
    return filterSlot
  },
  set(element: HTMLElement | null): void {
    if (element === null || filterSlot === null) {
      if (element !== null && element.closest('[role="dialog"]')) return
      filterSlot = element
      filterListeners.forEach((listener) => { listener() })
    }
  },
}

/** Ref callback of the empty slot under the title in the page's main table panel: claims it for the filter bar while mounted. */
export function claimFilterSlot(element: HTMLElement | null): () => void {
  pageFilterSlot.set(element)
  return () => { pageFilterSlot.set(null) }
}
