import type { ColumnDef } from '@tanstack/react-table'
import { MoreHorizontal } from '@app/components/icons/fontAwesome'
import { IconButton, type IconButtonProps } from '@app/components/ui/IconButton'
import { MenuDropdown, type MenuItemDef } from '@app/components/ui/MenuDropdown'
import { Tooltip } from '@app/components/ui/Tooltip'
import { toPascalCase } from '@app/utilities/valueConvert'

/** Row actions shown as icon buttons; a longer list keeps this many and moves the rest into the "More" menu (Unified Directory rule). */
const DEFAULT_MAX_DIRECT_ACTIONS = 4

/** An action of a row: a menu item that may also say why it is disabled (shown as a tooltip and read as part of the button name). */
export interface RowActionItem extends MenuItemDef {
  /** Why the action cannot be used on this row ("A System Item Cannot Be Deleted."). Only meaningful with `disabled`. */
  disabledReason?: string
}

/** The icon button tone of a row action: every icon, a destructive one included, takes the theme primary colour (owner request 2026-12-04); the "..." menu keeps the red item text. */
const ROW_ACTION_TONE: NonNullable<IconButtonProps['tone']> = 'primary'

/** A row action shows the hand cursor on hover, as a link (owner request 2026-12-07); a disabled one gets none (`pointer-events-none`). */
const ROW_ACTION_CURSOR = 'cursor-pointer'

/**
 * The actions column (`DataTable` always places it first) whose icon buttons are built per row (view, edit, delete ...). An item without an icon, or the items beyond
 * four, open from a "..." menu instead. Excluded from the column menu and the CSV. When the table has an `id` (`tblUsers`) the "..." trigger is
 * `{id}Row{rowId}Actions` and the open menu `{id}Row{rowId}Menu`; every icon button and menu item carries the id of its definition followed by the row id
 * (`menuItemEditPriest` becomes `menuItemEditPriest12`), so the ids are unique in the table.
 *
 * Each button is named by its action only ("View", "Edit", "Delete"), in its label and tooltip (Donor owner rule, 2026-11-25: no row name added).
 * A disabled item with a `disabledReason` adds the reason to its name and shows it in a tooltip.
 * `maxDirect` raises the number of icon buttons shown before the "..." menu (default 4) for a page whose rows must show every action.
 * `header` is the visible column title, "Actions" by default (owner request 2026-12-04, as in Event, Parish Acutis and Congregation); an empty text leaves a title read by a screen reader only.
 */
export function actionsColumn<T>(items: (row: T) => RowActionItem[], maxDirect: number = DEFAULT_MAX_DIRECT_ACTIONS, header: string = 'Actions'): ColumnDef<T> {
  return {
    id: 'actions',
    header: () => (header ? <span>{header}</span> : <span className="sr-only">Actions</span>),
    enableSorting: false,
    enableHiding: false,
    meta: { align: 'left', system: true, fit: true },
    cell: ({ row, table }) => {
      const rowId = table.options.meta?.tableId ? `${table.options.meta.tableId}Row${row.id}` : undefined
      const suffix = toPascalCase(row.id)
      const all = items(row.original)
      const withIcon = all.filter((item) => item.icon !== undefined)
      const direct = withIcon.length === all.length && all.length <= maxDirect ? all : withIcon.slice(0, maxDirect - 1)
      const overflow = all.filter((item) => !direct.includes(item)).map((item): MenuItemDef => ({ key: item.key, id: item.id ? `${item.id}${suffix}` : undefined, label: item.label, icon: item.icon, tone: item.tone, disabled: item.disabled, onSelect: item.onSelect }))
      return (
        <div className="flex flex-nowrap items-center justify-start gap-0.5">
          {direct.map((item) => {
            const reason = item.disabled ? item.disabledReason : undefined
            // Only the action's own name (View, Edit, Delete): owner rule 2026-11-25, as the menu items.
            const name = [item.label, reason].filter(Boolean).join(', ')
            const button = <IconButton key={item.key} id={item.id ? `${item.id}${suffix}` : undefined} label={name} tone={ROW_ACTION_TONE} size="xs" className={ROW_ACTION_CURSOR} icon={item.icon} disabled={item.disabled} onClick={item.onSelect} />
            return reason ? <Tooltip key={item.key} text={reason}>{button}</Tooltip> : button
          })}
          {overflow.length > 0 && (
            <MenuDropdown
              id={rowId ? `${rowId}Menu` : undefined}
              items={overflow}
              render={(props) => <IconButton id={rowId ? `${rowId}Actions` : undefined} label="More Actions" tone={ROW_ACTION_TONE} size="xs" className={ROW_ACTION_CURSOR} icon={<MoreHorizontal className="size-4" />} {...props} />}
            />
          )}
        </div>
      )
    },
  }
}
