import type { ColumnDef } from '@tanstack/react-table'
import { MoreHorizontal } from 'lucide-react'
import { IconButton } from '@app/components/ui/IconButton'
import type { MenuItemDef } from '@app/components/ui/MenuDropdown'

/** The text of an id part for an action key: letters and digits only, first letter capital (`view` -> `View`). */
const idPart = (key: string): string => {
  const clean = key.replace(/[^A-Za-z0-9]/g, '')
  return clean.charAt(0).toUpperCase() + clean.slice(1)
}

/**
 * The "Actions" column: one icon button per action of the row (built per row), shown as the first column of the table (the table moves it
 * there). An action without an icon shows the "more" icon; a `danger` action is red; a disabled action is dimmed. Excluded from the column
 * menu and the CSV. When the table has an `id` (`tblEvents`) each button is `ibtn{Action}{Table}{rowId}` (`ibtnEditEvents12`).
 */
export function actionsColumn<T>(items: (row: T) => MenuItemDef[]): ColumnDef<T> {
  return {
    id: 'actions',
    header: 'Actions',
    enableSorting: false,
    enableHiding: false,
    meta: { align: 'left', system: true },
    cell: ({ row, table }) => {
      const tableName = table.options.meta?.tableId?.replace(/^tbl/, '')
      return (
        <div className="flex items-center gap-1">
          {items(row.original).map((item) => (
            <IconButton
              key={item.key}
              id={tableName ? `ibtn${idPart(item.key)}${tableName}${row.id}` : undefined}
              label={item.label}
              size="sm"
              tone={item.tone === 'danger' ? 'danger' : 'primary'}
              icon={item.icon ?? <MoreHorizontal className="size-4" />}
              disabled={item.disabled}
              onClick={item.onSelect}
            />
          ))}
        </div>
      )
    },
  }
}
