import { Button, type MenuItemDef } from '@app/components/ui'

export interface EventMoreMenuProps {
  /** Id of the group (`menuAttendeeMore`); kept so the pages that name it keep working. */
  id: string
  /** The secondary actions of the page, in the order they show. */
  items: MenuItemDef[]
}

/**
 * The secondary actions of an event page title (Choose Another Event, Import ...), each as its own outline button beside the primary action, so every
 * action is visible at once instead of hidden in a "More" menu (owner request 2026-11-23). The name stays from the menu it replaced; an item keeps its
 * `id`, label, icon and `disabled` state, and the primary action stays the only filled button.
 */
export function EventMoreMenu({ items }: EventMoreMenuProps) {
  return (
    <>
      {items.map((item) => (
        <Button key={item.key} id={item.id} variant="outline" startIcon={item.icon} disabled={item.disabled} onClick={item.onSelect}>{item.label}</Button>
      ))}
    </>
  )
}
