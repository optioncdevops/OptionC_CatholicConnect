import type { ColumnDef } from '@tanstack/react-table'
import { MoreHorizontal } from 'lucide-react'
import { IconButton } from '@app/components/ui/IconButton'
import { MenuDropdown, type MenuItemDef } from '@app/components/ui/MenuDropdown'

/**
 * A trailing "..." column whose menu is built per row. Excluded from the column menu and the CSV. When the table has an `id`
 * (`tblUsers`) the trigger is `{id}Row{rowId}Actions` and the open menu `{id}Row{rowId}Menu`; the items carry the ids of their definitions.
 */
export function actionsColumn<T>(items: (row: T) => MenuItemDef[]): ColumnDef<T> {
  return {
    id: 'actions',
    header: () => <span className="sr-only">Actions</span>,
    enableSorting: false,
    enableHiding: false,
    meta: { align: 'right', system: true },
    cell: ({ row, table }) => {
      const rowId = table.options.meta?.tableId ? `${table.options.meta.tableId}Row${row.id}` : undefined
      return (
        <MenuDropdown
          id={rowId ? `${rowId}Menu` : undefined}
          items={items(row.original)}
          render={(props) => <IconButton id={rowId ? `${rowId}Actions` : undefined} label="Row Actions" size="sm" icon={<MoreHorizontal className="size-4" />} {...props} />}
        />
      )
    },
  }
}
