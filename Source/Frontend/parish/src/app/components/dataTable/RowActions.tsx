import { Fragment } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { MoreHorizontal } from '@app/components/icons/fontAwesome'
import { IconButton, type IconButtonProps } from '@app/components/ui/IconButton'
import { MenuDropdown, type MenuItemDef } from '@app/components/ui/MenuDropdown'
import { toPascalCase } from '@app/utilities/valueConvert'

/** Row actions shown as icon buttons; a longer list keeps this many and moves the rest into the "More" menu (Unified Directory rule). */
const DEFAULT_MAX_DIRECT_ACTIONS = 4

/** An action of a row: a menu item that may also say why it is disabled (shown as a tooltip and read as part of the button name). */
export interface RowActionItem extends MenuItemDef {
  /** Why the action cannot be used on this row ("A System Item Cannot Be Deleted."). Only meaningful with `disabled`. */
  disabledReason?: string
  /** Keep this action inside the "..." menu rather than showing it as a standalone icon button. */
  menuOnly?: boolean
}

/** The icon button tone of a row action: every icon, a destructive one included, takes the theme primary colour (owner request 2026-12-04); the "..." menu keeps the red item text. */
const ROW_ACTION_TONE: NonNullable<IconButtonProps['tone']> = 'primary'

/** A row action shows the hand cursor on hover, as a link (owner request 2026-12-07); a disabled one gets none (`pointer-events-none`). */
const ROW_ACTION_CURSOR = 'cursor-pointer'

export interface RowActionsMenuProps {
  /** Prefix for action button/menu ids (`tblPrayerRequestsRow12`). */
  rowDomId?: string
  /** Suffix appended to each item's `id` (`12`). */
  suffix?: string
  /** Human-readable name of the row for screen readers. */
  rowLabel?: string
  /** Action definitions in display order. */
  items: RowActionItem[]
  /** Maximum direct icon buttons before moving extras into the "..." menu. */
  maxDirect?: number
}

/** Shared row-action bar used by both desktop `DataTable` rows and responsive mobile cards. */
export function RowActionsMenu({ rowDomId, suffix = '', rowLabel, items, maxDirect = DEFAULT_MAX_DIRECT_ACTIONS }: RowActionsMenuProps) {
  if (items.length === 0) return null
  const who = rowLabel?.trim() ?? ''
  const withIcon = items.filter((item) => item.icon !== undefined && !item.menuOnly)
  const hasMenuOnly = items.some((item) => item.menuOnly)
  const direct = !hasMenuOnly && withIcon.length === items.length && items.length <= maxDirect ? items : withIcon.slice(0, maxDirect)
  const overflow = items.filter((item) => !direct.includes(item)).map((item): MenuItemDef => ({
    key: item.key,
    id: item.id ? `${item.id}${suffix}` : undefined,
    label: item.label,
    icon: item.icon,
    tone: item.tone,
    disabled: item.disabled,
    onSelect: item.onSelect,
  }))
  return (
    <div className="flex flex-nowrap items-center justify-start gap-0.5">
      {direct.map((item) => {
        const reason = item.disabled ? item.disabledReason : undefined
        const name = [who ? `${item.label} ${who}` : item.label, reason].filter(Boolean).join(', ')
        return (
          <Fragment key={item.key}>
            <IconButton id={item.id ? `${item.id}${suffix}` : undefined} label={name} tip={reason ?? item.label} tone={ROW_ACTION_TONE} size="sm" className={ROW_ACTION_CURSOR} icon={item.icon} disabled={item.disabled} onClick={item.onSelect} />
          </Fragment>
        )
      })}
      {overflow.length > 0 && (
        <MenuDropdown
          id={rowDomId ? `${rowDomId}Menu` : undefined}
          items={overflow}
          render={(props) => <IconButton id={rowDomId ? `${rowDomId}Actions` : undefined} label={who ? `More Actions For ${who}` : 'More Actions'} tip="More Actions" tone={ROW_ACTION_TONE} size="sm" className={ROW_ACTION_CURSOR} icon={<MoreHorizontal className="size-4" />} {...props} />}
        />
      )}
    </div>
  )
}

/**
 * The actions column (`DataTable` always places it first) whose icon buttons are built per row (view, edit, delete ...). An item without an icon, or the items beyond
 * four, open from a "..." menu instead. Excluded from the column menu and the CSV. When the table has an `id` (`tblUsers`) the "..." trigger is
 * `{id}Row{rowId}Actions` and the open menu `{id}Row{rowId}Menu`; every icon button and menu item carries the id of its definition followed by the row id
 * (`menuItemEditPriest` becomes `menuItemEditPriest12`), so the ids are unique in the table.
 *
 * `rowLabel` names the row for a screen reader: the button label becomes "Edit Fr. John Smith" instead of "Edit" (the tooltip shows the action only: "Edit").
 * A disabled item with a `disabledReason` adds the reason to its name and shows it in a tooltip.
 * `maxDirect` raises the number of icon buttons shown before the "..." menu (default 4) for a page whose rows must show every action.
 */
export function actionsColumn<T>(items: (row: T) => RowActionItem[], rowLabel?: (row: T) => string, maxDirect: number = DEFAULT_MAX_DIRECT_ACTIONS): ColumnDef<T> {
  return {
    id: 'actions',
    header: () => 'Actions',
    enableSorting: false,
    enableHiding: false,
    meta: { align: 'left', system: true },
    cell: ({ row, table }) => {
      const rowId = table.options.meta?.tableId ? `${table.options.meta.tableId}Row${row.id}` : undefined
      const suffix = toPascalCase(row.id)
      return <RowActionsMenu rowDomId={rowId} suffix={suffix} rowLabel={rowLabel?.(row.original)} items={items(row.original)} maxDirect={maxDirect} />
    },
  }
}
