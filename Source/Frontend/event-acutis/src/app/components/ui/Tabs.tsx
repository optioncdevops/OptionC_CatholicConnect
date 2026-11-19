import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface TabItem<K extends string = string> {
  key: K
  /** Id of the tab button (`tabCountry`). */
  id?: string
  label: ReactNode
  badge?: ReactNode
  disabled?: boolean
}

export interface TabsProps<K extends string> {
  /** Id of the tab strip (`tabsLocation`). */
  id?: string
  items: TabItem<K>[]
  value: K
  onChange: (key: K) => void
  /** Lets the tabs wrap onto more lines so that all of them show, instead of scrolling sideways. */
  wrap?: boolean
  className?: string
}

/** Controlled tab strip with arrow-key navigation. The caller renders the active panel. */
export function Tabs<K extends string>({ id, items, value, onChange, wrap, className }: TabsProps<K>) {
  const enabled = items.filter((item) => !item.disabled)
  const move = (step: number) => {
    const index = enabled.findIndex((item) => item.key === value)
    const next = enabled[(index + step + enabled.length) % enabled.length]
    if (next) onChange(next.key)
  }
  return (
    <div
      id={id}
      role="tablist"
      className={cn('flex gap-1 shadow-[inset_0_-1px_0_var(--color-line)]', wrap ? 'flex-wrap' : 'overflow-x-auto overflow-y-hidden', className)}
      onKeyDown={(e) => {
        if (e.key === 'ArrowRight') { e.preventDefault(); move(1) }
        if (e.key === 'ArrowLeft') { e.preventDefault(); move(-1) }
      }}
    >
      {items.map((item) => {
        const active = item.key === value
        return (
          <button
            key={item.key}
            id={item.id}
            type="button"
            role="tab"
            aria-selected={active}
            tabIndex={active ? 0 : -1}
            disabled={item.disabled}
            onClick={() => { onChange(item.key) }}
            className={cn(
              'inline-flex items-center gap-2 border-b-2 px-4 py-2.5 text-sm font-medium whitespace-nowrap transition-colors disabled:opacity-40',
              active ? 'border-primary-600 text-primary-700 dark:border-primary-400 dark:text-primary-300' : 'border-transparent text-fg-muted hover:text-fg',
            )}
          >
            {item.label}
            {item.badge}
          </button>
        )
      })}
    </div>
  )
}
