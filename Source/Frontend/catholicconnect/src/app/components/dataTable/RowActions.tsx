import type { ColumnDef } from '@tanstack/react-table'
import { MoreHorizontal } from 'lucide-react'
import { IconButton } from '@app/components/ui/IconButton'
import { MenuDropdown, type MenuItemDef } from '@app/components/ui/MenuDropdown'

/** A trailing "..." column whose menu is built per row. Excluded from the column menu and the CSV. */
export function actionsColumn<T>(items: (row: T) => MenuItemDef[]): ColumnDef<T> {
  return {
    id: 'actions',
    header: () => <span className="sr-only">Actions</span>,
    enableSorting: false,
    enableHiding: false,
    meta: { align: 'right', system: true },
    cell: ({ row }) => (
      <MenuDropdown items={items(row.original)} render={(props) => <IconButton label="Row actions" size="sm" icon={<MoreHorizontal className="size-4" />} {...props} />} />
    ),
  }
}
