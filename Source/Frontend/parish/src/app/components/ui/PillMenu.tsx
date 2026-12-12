import type { ReactNode } from 'react'
import { ChevronDown } from '@app/components/icons/fontAwesome'
import { MenuDropdown, type MenuItemDef } from './MenuDropdown'

export interface PillMenuItem {
  key: string
  /** Id of the item (`menuItemAIModelAuto`). */
  id?: string
  label: string
  /** One short line under the label. */
  description?: string
}

export interface PillMenuProps {
  /** Id of the pill button (`ddlAIChatModel`); the open menu gets `{id}Menu`. */
  id?: string
  /** What the choice is about, read aloud with the chosen text ("Model"). */
  label: string
  /** The text of the pill: the chosen item's label. */
  value: string
  items: readonly PillMenuItem[]
  /** The key of the chosen item; it is ticked in the menu. */
  selectedKey: string
  onSelect: (key: string) => void
  /** A small glyph before the text. */
  icon?: ReactNode
  disabled?: boolean
  /** Which edge of the pill the open menu lines up with; default `right`. */
  align?: 'left' | 'right'
}

/** A small rounded button that shows the current choice and opens a menu of the choices (each with an optional description and a tick on the chosen one); the menu follows the keyboard rules of `MenuDropdown`. */
export function PillMenu({ id, label, value, items, selectedKey, onSelect, icon, disabled, align = 'right' }: PillMenuProps) {
  const menuItems: MenuItemDef[] = items.map((item) => ({
    key: item.key,
    id: item.id,
    label: item.label,
    description: item.description,
    checked: item.key === selectedKey,
    onSelect: () => { onSelect(item.key) },
  }))
  return (
    <MenuDropdown
      id={id ? `${id}Menu` : undefined}
      align={align}
      items={menuItems}
      render={(trigger) => (
        <button
          id={id}
          type="button"
          disabled={disabled}
          aria-label={`${label}: ${value}`}
          className="inline-flex h-8 max-w-48 items-center gap-1.5 rounded-full border border-line bg-surface px-3 text-xs font-medium text-fg-muted transition-colors hover:border-primary-300 hover:bg-primary-50/50 hover:text-fg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-surface-raised dark:hover:border-primary-700 dark:hover:bg-primary-950/40"
          {...trigger}
        >
          {icon ? <span className="flex shrink-0 text-primary-600 dark:text-primary-300 [&>svg]:size-3.5" aria-hidden>{icon}</span> : null}
          <span className="truncate">{value}</span>
          <ChevronDown className="size-3 shrink-0" aria-hidden />
        </button>
      )}
    />
  )
}
