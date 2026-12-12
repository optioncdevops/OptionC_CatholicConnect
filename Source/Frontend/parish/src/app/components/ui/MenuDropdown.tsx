import { useEffect, useId, useLayoutEffect, useRef, useState, type CSSProperties, type KeyboardEvent, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { Check } from '@app/components/icons/fontAwesome'
import { useDisclosure } from '@app/hooks/useDisclosure'
import { cn } from '@app/utilities/cn'

export interface MenuItemDef {
  key: string
  /** Id of the item button (`menuItemDeleteUser`). */
  id?: string
  label: string
  icon?: ReactNode
  tone?: 'neutral' | 'danger'
  /** One short line under the label. */
  description?: string
  /** Marks the item as a choice of a set: `true` draws a tick and `aria-checked` says so (the item is then a `menuitemradio`); leave it out for an ordinary action. */
  checked?: boolean
  disabled?: boolean
  onSelect: () => void
}

/** What the trigger element must receive (spread it on the button). */
export interface MenuTriggerProps {
  onClick: () => void
  onKeyDown: (e: KeyboardEvent) => void
  'aria-expanded': boolean
  'aria-haspopup': 'menu'
  'aria-controls': string | undefined
}

export interface MenuDropdownProps {
  /** Id of the open menu (`menuUserRow`). */
  id?: string
  /** The element that opens the menu (a button). It receives the toggle, the keys and the ARIA attributes through `render`. */
  render: (props: MenuTriggerProps) => ReactNode
  items: MenuItemDef[]
  align?: 'left' | 'right'
  header?: ReactNode
}

/**
 * A small action menu following the WAI-ARIA menu button pattern: opening moves focus to an item, Arrow Up and Down, Home and End move between the enabled items,
 * Escape closes and returns to the trigger, Tab closes. It also closes on a pick or an outside press.
 */
export function MenuDropdown({ id, render, items, align = 'right', header }: MenuDropdownProps) {
  const { open, onClose, setOpen } = useDisclosure()
  const autoId = useId()
  const menuId = id ?? autoId
  const ref = useRef<HTMLDivElement>(null)
  const menuRef = useRef<HTMLDivElement>(null)
  const pending = useRef<'first' | 'last' | null>(null)
  const [current, setCurrent] = useState<string | null>(null)
  const [position, setPosition] = useState<CSSProperties>()

  /** The menu is drawn in the page body, so a table or card that scrolls never cuts it off; it sits under the trigger (above it when there is no room below). */
  useLayoutEffect(() => {
    if (!open) return
    const box = ref.current?.getBoundingClientRect()
    const height = menuRef.current?.offsetHeight ?? 0
    const width = menuRef.current?.offsetWidth ?? 0
    if (!box) return
    const below = box.bottom + 8
    const top = below + height > window.innerHeight && box.top - 8 - height >= 0 ? box.top - 8 - height : below
    const left = align === 'right' ? Math.max(8, box.right - width) : Math.min(box.left, Math.max(8, window.innerWidth - width - 8))
    setPosition({ position: 'fixed', top, left })
  }, [open, align])

  useEffect(() => {
    if (!open) return
    const onOutside = (e: PointerEvent) => {
      const target = e.target as Node
      if (!ref.current?.contains(target) && !menuRef.current?.contains(target)) onClose()
    }
    const onEscape = (e: globalThis.KeyboardEvent) => { if (e.key === 'Escape') onClose() }
    const onMove = () => { onClose() }
    document.addEventListener('pointerdown', onOutside)
    document.addEventListener('keydown', onEscape)
    window.addEventListener('resize', onMove)
    window.addEventListener('scroll', onMove, true)
    return () => {
      document.removeEventListener('pointerdown', onOutside)
      document.removeEventListener('keydown', onEscape)
      window.removeEventListener('resize', onMove)
      window.removeEventListener('scroll', onMove, true)
    }
  }, [open, onClose])

  const trigger = () => ref.current?.querySelector<HTMLElement>('[aria-haspopup="menu"]') ?? null
  const enabled = () => Array.from(menuRef.current?.querySelectorAll<HTMLElement>('[role^="menuitem"]:not(:disabled)') ?? [])

  const openWith = (where: 'first' | 'last') => {
    pending.current = where
    setOpen(true)
  }
  const close = (restore: boolean) => {
    onClose()
    setCurrent(null)
    if (restore) trigger()?.focus()
  }

  useEffect(() => {
    if (!open || !pending.current) return
    const list = Array.from(menuRef.current?.querySelectorAll<HTMLElement>('[role^="menuitem"]:not(:disabled)') ?? [])
    const target = pending.current === 'last' ? list[list.length - 1] : list[0]
    pending.current = null
    target?.focus()
  }, [open])

  const onTriggerKey = (e: KeyboardEvent) => {
    if (e.key === 'ArrowDown') { e.preventDefault(); if (open) enabled()[0]?.focus(); else openWith('first') }
    else if (e.key === 'ArrowUp') { e.preventDefault(); if (open) { const list = enabled(); list[list.length - 1]?.focus() } else openWith('last') }
  }

  const onMenuKey = (e: KeyboardEvent) => {
    const list = enabled()
    const index = list.indexOf(document.activeElement as HTMLElement)
    if (e.key === 'ArrowDown') { e.preventDefault(); list[(index + 1) % list.length]?.focus() }
    else if (e.key === 'ArrowUp') { e.preventDefault(); list[(index - 1 + list.length) % list.length]?.focus() }
    else if (e.key === 'Home') { e.preventDefault(); list[0]?.focus() }
    else if (e.key === 'End') { e.preventDefault(); list[list.length - 1]?.focus() }
    else if (e.key === 'Escape') { e.preventDefault(); close(true) }
    else if (e.key === 'Tab') { trigger()?.focus(); close(false) }
  }

  return (
    <div ref={ref} className="relative inline-block" onKeyDown={(e) => { if (open && e.key === 'Escape' && !menuRef.current?.contains(e.target as Node)) close(true) }}>
      {render({
        onClick: () => { if (open) close(false); else openWith('first') },
        onKeyDown: onTriggerKey,
        'aria-expanded': open,
        'aria-haspopup': 'menu',
        'aria-controls': open ? menuId : undefined,
      })}
      {open && createPortal(
        <div ref={menuRef} id={menuId} role="menu" onKeyDown={onMenuKey} style={position ?? { position: 'fixed', top: 0, left: 0, visibility: 'hidden' }} className="z-50 w-max min-w-48 max-w-[min(20rem,calc(100vw-2rem))] animate-pop-in rounded-lg border border-line bg-surface-raised p-1 shadow-pop">
          {header && <div className="border-b border-line px-3 py-2 [overflow-wrap:anywhere]">{header}</div>}
          {items.map((item) => (
            <button
              key={item.key}
              id={item.id}
              type="button"
              role={item.checked === undefined ? 'menuitem' : 'menuitemradio'}
              aria-checked={item.checked}
              tabIndex={current === item.key ? 0 : -1}
              disabled={item.disabled}
              onFocus={() => { setCurrent(item.key) }}
              onClick={() => { close(true); item.onSelect() }}
              className={cn(
                'flex w-full items-center gap-2 rounded-md px-3 py-2 text-left text-sm transition-colors focus-visible:bg-surface-muted focus-visible:outline-none disabled:opacity-40',
                item.tone === 'danger' ? 'text-danger-600 hover:bg-danger-50 focus-visible:bg-danger-50 dark:text-danger-400 dark:hover:bg-danger-700/20 dark:focus-visible:bg-danger-700/20' : 'text-fg hover:bg-surface-muted',
              )}
            >
              {item.icon}
              {item.description ? <span className="flex min-w-0 flex-col"><span>{item.label}</span><span className="text-xs text-fg-muted">{item.description}</span></span> : item.label}
              {item.checked ? <Check className="ml-auto size-4 shrink-0 text-primary-600 dark:text-primary-300" aria-hidden /> : null}
            </button>
          ))}
        </div>,
        document.body,
      )}
    </div>
  )
}
