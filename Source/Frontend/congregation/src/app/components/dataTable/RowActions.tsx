import type { ColumnDef } from '@tanstack/react-table'
import { MoreHorizontal } from 'lucide-react'
import { IconButton, type IconButtonProps } from '@app/components/ui/IconButton'
import { MenuDropdown, type MenuItemDef } from '@app/components/ui/MenuDropdown'

/** Row actions shown as icon buttons; a longer list keeps this many and moves the rest into the "More" menu (Unified Directory rule). */
const MAX_DIRECT_ACTIONS = 4

/** The icon button tone of a menu item: a destructive item is red, every other one takes the brand colour. */
const toneOf = (item: MenuItemDef): NonNullable<IconButtonProps['tone']> => (item.tone === 'danger' ? 'danger' : 'primary')

/**
 * The actions column (`DataTable` always places it first) whose icon buttons are built per row (view, edit, delete ...). An item without an icon, or the items beyond
 * four, open from a "..." menu instead. Excluded from the column menu and the CSV. When the table has an `id` (`tblUsers`) the "..." trigger is
 * `{id}Row{rowId}Actions` and the open menu `{id}Row{rowId}Menu`; every icon button and menu item carries the id of its definition.
 */
export function actionsColumn<T>(items: (row: T) => MenuItemDef[]): ColumnDef<T> {
  return {
    id: 'actions',
    header: () => <span className="sr-only">Actions</span>,
    enableSorting: false,
    enableHiding: false,
    meta: { align: 'left', system: true },
    cell: ({ row, table }) => {
      const rowId = table.options.meta?.tableId ? `${table.options.meta.tableId}Row${row.id}` : undefined
      const all = items(row.original)
      const withIcon = all.filter((item) => item.icon !== undefined)
      const direct = withIcon.length === all.length && all.length <= MAX_DIRECT_ACTIONS ? all : withIcon.slice(0, MAX_DIRECT_ACTIONS - 1)
      const overflow = all.filter((item) => !direct.includes(item))
      return (
        <div className="flex flex-nowrap items-center justify-start gap-0.5">
          {direct.map((item) => (
            <IconButton key={item.key} id={item.id} label={item.label} tone={toneOf(item)} size="sm" icon={item.icon} disabled={item.disabled} onClick={item.onSelect} />
          ))}
          {overflow.length > 0 && (
            <MenuDropdown
              id={rowId ? `${rowId}Menu` : undefined}
              items={overflow}
              render={(props) => <IconButton id={rowId ? `${rowId}Actions` : undefined} label="More Actions" size="sm" icon={<MoreHorizontal className="size-4" />} {...props} />}
            />
          )}
        </div>
      )
    },
  }
}
