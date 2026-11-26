import { claimEventHeaderSlot } from './pageHeaderSlot'

/** The empty place under the tabs of an event page: the `PageHeader` of a page with no form panel draws its title band here, so the tabs come first. It takes no space while empty. */
export function EventHeaderSlot() {
  return <div ref={claimEventHeaderSlot} className="empty:hidden" />
}
