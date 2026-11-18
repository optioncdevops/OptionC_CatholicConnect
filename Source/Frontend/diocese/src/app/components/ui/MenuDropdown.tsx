import { useRef, type ReactNode } from 'react'
import { useClickOutside } from '@app/hooks/useClickOutside'
import { useDisclosure } from '@app/hooks/useDisclosure'
import { cn } from '@app/utilities/cn'

export interface MenuItemDef {
  key: string
  /** Id of the item button (`menuItemDeleteUser`). */
  id?: string
  label: string
  icon?: ReactNode
  tone?: 'neutral' | 'danger'
  disabled?: boolean
  onSelect: () => void
}

export interface MenuDropdownProps {
  /** Id of the open menu (`menuUserRow`). */
  id?: string
  /** The element that opens the menu (a button). It receives the toggle through `render`. */
  render: (props: { onClick: () => void; 'aria-expanded': boolean; 'aria-haspopup': 'menu' }) => ReactNode
  items: MenuItemDef[]
  align?: 'left' | 'right'
  header?: ReactNode
}

/** A small action menu that closes on a pick, an outside press or Escape. */
export function MenuDropdown({ id, render, items, align = 'right', header }: MenuDropdownProps) {
  const { open, onToggle, onClose } = useDisclosure()
  const ref = useRef<HTMLDivElement>(null)
  useClickOutside(ref, onClose, open)

  return (
    <div ref={ref} className="relative inline-block">
      {render({ onClick: onToggle, 'aria-expanded': open, 'aria-haspopup': 'menu' })}
      {open && (
        <div id={id} role="menu" className={cn('absolute z-40 mt-2 w-max min-w-48 max-w-[min(20rem,calc(100vw-2rem))] animate-pop-in rounded-lg border border-line bg-surface-raised p-1 shadow-pop', align === 'right' ? 'right-0' : 'left-0')}>
          {header && <div className="border-b border-line px-3 py-2 [overflow-wrap:anywhere]">{header}</div>}
          {items.map((item) => (
            <button
              key={item.key}
              id={item.id}
              type="button"
              role="menuitem"
              disabled={item.disabled}
              onClick={() => { onClose(); item.onSelect() }}
              className={cn(
                'flex w-full items-center gap-2 rounded-md px-3 py-2 text-left text-sm transition-colors disabled:opacity-40',
                item.tone === 'danger' ? 'text-danger-600 hover:bg-danger-50 dark:hover:bg-danger-700/20' : 'text-fg hover:bg-surface-muted',
              )}
            >
              {item.icon}
              {item.label}
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
