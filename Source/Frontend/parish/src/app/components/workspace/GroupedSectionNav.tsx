import type { ReactNode } from 'react'
import { Dropdown } from '@app/components/formControls/Dropdown'
import { cn } from '@app/utilities/cn'

export interface GroupedSectionItem<K extends string = string> {
  key: K
  id?: string
  label: string
  icon?: ReactNode
}

export interface GroupedSectionGroup<K extends string = string> {
  key: string
  label: string
  items: readonly GroupedSectionItem<K>[]
}

export interface GroupedSectionNavProps<K extends string = string> {
  id?: string
  ariaLabel: string
  mobileLabel?: string
  groups: readonly GroupedSectionGroup<K>[]
  value: K
  onChange: (key: K) => void
  children: ReactNode
}

/**
 * Grouped section layout: a vertical left-hand grouped navigation rail on desktop (`md+`) paired with a compact grouped section picker dropdown on mobile,
 * keeping search/tables/cards free from horizontal scrolling across light and dark themes.
 */
export function GroupedSectionNav<K extends string>({
  id,
  ariaLabel,
  mobileLabel = 'Section',
  groups,
  value,
  onChange,
  children,
}: GroupedSectionNavProps<K>) {
  const mobileOptions = groups.map((group) => ({
    label: group.label,
    options: group.items.map((item) => ({ id: item.key, value: item.label })),
  }))

  return (
    <div className="space-y-4 md:grid md:grid-cols-[232px_minmax(0,1fr)] md:items-start md:gap-5 md:space-y-0">
      <div className="md:hidden">
        <Dropdown
          name={id ? `${id}Mobile` : undefined}
          label={mobileLabel}
          isGrouped
          options={mobileOptions}
          value={value}
          searchable={false}
          clearable={false}
          onValueChange={(next) => {
            if (typeof next === 'string' && next !== '') onChange(next as K)
          }}
        />
      </div>
      <nav
        id={id}
        aria-label={ariaLabel}
        className="hidden rounded-xl border border-line bg-surface p-2.5 shadow-card md:block dark:bg-surface-raised"
      >
        <div className="space-y-3">
          {groups.map((group) => (
            <div key={group.key} className="space-y-1">
              <div className="px-2.5 pt-1 text-[11px] font-semibold tracking-wider text-fg-subtle uppercase">
                {group.label}
              </div>
              <div className="flex flex-col gap-0.5">
                {group.items.map((item) => {
                  const active = item.key === value
                  return (
                    <button
                      key={item.key}
                      id={item.id ?? (id ? `${id}-${item.key}` : undefined)}
                      type="button"
                      aria-current={active ? 'page' : undefined}
                      onClick={() => { onChange(item.key) }}
                      className={cn(
                        'flex w-full items-center gap-2.5 rounded-lg px-2.5 py-1.5 text-left text-sm transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
                        active
                          ? 'bg-primary-50 font-semibold text-primary-700 dark:bg-primary-950 dark:text-primary-200'
                          : 'font-medium text-fg-muted hover:bg-surface-muted hover:text-fg',
                      )}
                    >
                      {item.icon ? (
                        <span className={cn('inline-flex shrink-0 [&_svg]:size-4', active ? 'text-primary-600 dark:text-primary-300' : 'text-fg-subtle')} aria-hidden>
                          {item.icon}
                        </span>
                      ) : null}
                      <span className="min-w-0 truncate">{item.label}</span>
                    </button>
                  )
                })}
              </div>
            </div>
          ))}
        </div>
      </nav>
      <div className="min-w-0">{children}</div>
    </div>
  )
}
