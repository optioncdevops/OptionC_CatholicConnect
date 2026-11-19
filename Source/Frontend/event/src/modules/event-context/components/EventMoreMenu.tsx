import { ChevronDown, Ellipsis } from 'lucide-react'
import { Button, Icon, MenuDropdown, type MenuItemDef } from '@app/components/ui'

export interface EventMoreMenuProps {
  /** Id of the menu (`menuAttendeeMore`); the button gets `{id}Button`. */
  id: string
  /** The secondary actions of the page, in the order they show. */
  items: MenuItemDef[]
}

/** The "More" button of an event page title: the secondary actions (Choose Another Event, Import ...) in one menu, so the primary action stays the only highlighted button. */
export function EventMoreMenu({ id, items }: EventMoreMenuProps) {
  return (
    <MenuDropdown
      id={id}
      items={items}
      render={(trigger) => (
        <Button id={`${id}Button`} variant="outline" startIcon={<Icon as={Ellipsis} />} endIcon={<Icon as={ChevronDown} />} {...trigger}>More</Button>
      )}
    />
  )
}
