import { useId, useRef, type ReactNode } from 'react'
import { Dropdown } from '@app/components/formControls/Dropdown'
import { cn } from '@app/utilities/cn'

export interface TabItem<K extends string = string> {
  key: K
  /** Id of the tab button (`tabCountry`). */
  id?: string
  label: ReactNode
  /** A small icon before the label. */
  icon?: ReactNode
  badge?: ReactNode
  disabled?: boolean
}

export interface TabsProps<K extends string> {
  /** Id of the tab strip (`tabsLocation`). It is also the base of the tab and panel ids (see `TabPanel`). */
  id?: string
  items: TabItem<K>[]
  value: K
  onChange: (key: K) => void
  /** Lets the tabs wrap onto more lines so that all of them show, instead of scrolling sideways. */
  wrap?: boolean
  /** `folder` (default): bordered tabs on a shared baseline. `underline`: plain text tabs, the active one carries a brand-colour line under it. `pill`: rounded tabs without a line, the active one filled with the brand colour. */
  variant?: 'folder' | 'underline' | 'pill'
  /** Optional label for a mobile (`< sm`) dropdown picker when a tab strip has many tabs so tabs never scroll horizontally on phones. */
  mobilePickerLabel?: string
  className?: string
}

/** The id the tab of `key` gets when its item has no `id`: `{tabsId}-tab-{key}`. */
export const tabButtonId = (tabsId: string, key: string) => `${tabsId}-tab-${key}`
/** The id of the panel of `key`: `{tabsId}-panel-{key}`; the active tab points at it with `aria-controls`. */
export const tabPanelId = (tabsId: string, key: string) => `${tabsId}-panel-${key}`

export interface TabPanelProps {
  /** The `id` given to the `Tabs` strip. */
  tabsId: string
  /** The key of the tab this panel belongs to. */
  tabKey: string
  /** The id of the tab button when its item sets its own `id`. */
  tabId?: string
  /** Stretch the panel over the free height of a column parent and lay its children out in a column (a child can then fill and scroll itself). */
  fill?: boolean
  className?: string
  children?: ReactNode
}

/** The panel of the active tab: `role="tabpanel"`, labelled by its tab, with the id the active tab's `aria-controls` points at. */
export function TabPanel({ tabsId, tabKey, tabId, fill, className, children }: TabPanelProps) {
  return <div id={tabPanelId(tabsId, tabKey)} role="tabpanel" aria-labelledby={tabId ?? tabButtonId(tabsId, tabKey)} tabIndex={0} className={cn(fill && 'flex min-h-0 flex-1 flex-col', className)}>{children}</div>
}

/** Controlled tab strip drawn as real tabs: each tab is a bordered, rounded-top shape on a shared baseline; the active tab is white, joins the panel under it (it covers the baseline) and carries a 3 px brand-colour top edge; the other tabs are shaded and brighten on hover. A text label with an optional icon and badge, arrow keys, Home and End move between tabs. */
export function Tabs<K extends string>({ id, items, value, onChange, wrap, variant = 'folder', mobilePickerLabel, className }: TabsProps<K>) {
  const autoId = useId()
  const baseId = id ?? autoId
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
            name={id ? `${id}Mobile` : undefined}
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
        variant === 'pill' ? 'flex items-center gap-1 overflow-x-auto overflow-y-hidden p-1' : variant === 'underline' ? 'flex items-end gap-6 border-b border-line' : 'flex items-end gap-1 border-b border-line-strong',
        wrap ? 'flex-wrap' : 'overflow-x-auto overflow-y-hidden',
        className,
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
            className={variant === 'pill' ? cn(
              'inline-flex items-center gap-1.5 rounded-full px-3.5 py-1.5 text-sm font-semibold whitespace-nowrap transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:opacity-40 motion-reduce:transition-none',
              active ? 'bg-primary-600 text-white shadow-card' : 'text-fg-muted hover:bg-surface-muted hover:text-fg',
            ) : variant === 'underline' ? cn(
              '-mb-px inline-flex items-center gap-2 border-b-2 px-1 py-2 text-sm font-semibold whitespace-nowrap transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:opacity-40',
              active ? 'border-primary-600 text-primary-700 dark:border-primary-400 dark:text-primary-300' : 'border-transparent text-fg-muted hover:border-line-strong hover:text-fg',
            ) : cn(
              '-mb-px inline-flex items-center gap-2 rounded-t-lg border px-4 py-2.5 text-[0.9375rem] font-semibold whitespace-nowrap transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:opacity-40 motion-reduce:transition-none',
              active
                ? 'border-line-strong border-b-surface bg-surface text-primary-700 shadow-[inset_0_3px_0_0_var(--color-primary-600)] dark:text-primary-300 dark:shadow-[inset_0_3px_0_0_var(--color-primary-400)]'
                : 'border-line bg-surface-muted text-fg-muted hover:border-line-strong hover:bg-surface hover:text-fg',
            )}
          >
            {item.icon && <span className="flex [&>svg]:size-4" aria-hidden>{item.icon}</span>}
            {item.label}
            {item.badge}
          </button>
        )
      })}
    </div>
    </>
  )
}
