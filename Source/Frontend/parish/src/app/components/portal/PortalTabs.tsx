import { useId, useRef } from 'react'
import { Dropdown } from '@app/components/formControls/Dropdown'
import { tabButtonId, tabPanelId, type TabItem } from '@app/components/ui'
import { cn } from '@app/utilities/cn'

export interface PortalTabsProps<K extends string> {
  /** Id of the tab strip (`tabsPrayer`); it is also the base of the tab and panel ids, so a `TabPanel` with the same `tabsId` belongs to it. */
  id: string
  items: TabItem<K>[]
  value: K
  onChange: (key: K) => void
  /** Label of the picker that replaces the strip on a phone (`< md`), so many tabs never scroll sideways there. */
  mobilePickerLabel?: string
}

/**
 * The tab strip of a portal page: one white rounded bar holding soft pill tabs, in the language of the `PortalCard` header and the `MetricCard` tile (the chosen tab is a theme tint with a hairline ring and a brand-colour icon, the others are quiet
 * and tint on hover). It has the same roles, ids, arrow-key / Home / End navigation and phone picker as `Tabs`, so a `TabPanel` works with it unchanged. It sits straight on the tinted page body and the content follows as cards.
 */
export function PortalTabs<K extends string>({ id, items, value, onChange, mobilePickerLabel }: PortalTabsProps<K>) {
  const autoId = useId()
  const baseId = id || autoId
  const buttons = useRef(new Map<string, HTMLButtonElement>())
  const enabled = items.filter((item) => !item.disabled)

  const select = (item: TabItem<K> | undefined) => {
    if (!item) return
    onChange(item.key)
    buttons.current.get(item.key)?.focus()
  }
  const move = (step: number) => {
    const index = enabled.findIndex((item) => item.key === value)
    select(enabled[(index + step + enabled.length) % enabled.length])
  }

  return (
    <>
      {mobilePickerLabel ? (
        <div className="md:hidden">
          <Dropdown
            name={`${id}Mobile`}
            label={mobilePickerLabel}
            options={enabled.map((item) => ({ id: item.key, value: typeof item.label === 'string' ? item.label : item.key }))}
            value={value}
            searchable={false}
            clearable={false}
            onValueChange={(next) => {
              if (typeof next === 'string' && next !== '') onChange(next as K)
            }}
          />
        </div>
      ) : null}
      <div
        id={id}
        role="tablist"
        className={cn(
          mobilePickerLabel && 'hidden md:flex',
          'flex min-w-0 gap-1 overflow-x-auto overflow-y-hidden rounded-2xl border border-line bg-surface p-1.5 shadow-[0_1px_2px_rgb(16_24_40/0.04)] [scrollbar-width:thin] dark:bg-surface-raised',
        )}
        onKeyDown={(e) => {
          if (e.key === 'ArrowRight') { e.preventDefault(); move(1) }
          else if (e.key === 'ArrowLeft') { e.preventDefault(); move(-1) }
          else if (e.key === 'Home') { e.preventDefault(); select(enabled[0]) }
          else if (e.key === 'End') { e.preventDefault(); select(enabled[enabled.length - 1]) }
        }}
      >
        {items.map((item) => {
          const active = item.key === value
          return (
            <button
              key={item.key}
              ref={(node) => {
                if (node) buttons.current.set(item.key, node)
                else buttons.current.delete(item.key)
              }}
              id={item.id ?? tabButtonId(baseId, item.key)}
              type="button"
              role="tab"
              aria-selected={active}
              aria-controls={active ? tabPanelId(baseId, item.key) : undefined}
              tabIndex={active ? 0 : -1}
              disabled={item.disabled}
              onClick={() => { onChange(item.key) }}
              className={cn(
                'inline-flex items-center gap-2 rounded-xl px-3.5 py-2 text-sm font-semibold whitespace-nowrap transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:opacity-40 motion-reduce:transition-none',
                active
                  ? 'bg-primary-50 text-primary-700 ring-1 ring-primary-100 dark:bg-primary-500/15 dark:text-primary-300 dark:ring-line'
                  : 'text-fg-muted hover:bg-surface-muted hover:text-fg',
              )}
            >
              {item.icon ? <span className={cn('flex [&>svg]:size-4', active ? 'text-primary-600 dark:text-primary-300' : 'text-fg-subtle')} aria-hidden>{item.icon}</span> : null}
              {item.label}
              {item.badge}
            </button>
          )
        })}
      </div>
    </>
  )
}
