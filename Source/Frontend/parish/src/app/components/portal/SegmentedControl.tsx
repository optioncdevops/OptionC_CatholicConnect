import { cn } from '@app/utilities/cn'

export interface SegmentedItem<K extends string> {
  key: K
  /** Id of the segment (`filterAll`). */
  id?: string
  label: string
}

/**
 * A small two-to-four way switch for one choice inside a panel (All or Unread): a rounded track holding the options, the chosen one raised on a white tile with the theme colour.
 * Use it for a filter of the content below; use `Tabs` / `TabbedPanel` for the sections of a page.
 */
export function SegmentedControl<K extends string>({ id, label, items, value, onChange }: { id: string; /** What the choice is about, read aloud. */ label: string; items: readonly SegmentedItem<K>[]; value: K; onChange: (key: K) => void }) {
  return (
    <div id={id} role="radiogroup" aria-label={label} className="inline-flex gap-0.5 rounded-xl bg-surface-muted p-0.5 ring-1 ring-line dark:bg-surface">
      {items.map((item) => {
        const active = item.key === value
        return (
          <button
            key={item.key}
            id={item.id}
            type="button"
            role="radio"
            aria-checked={active}
            onClick={() => { onChange(item.key) }}
            className={cn(
              'rounded-[0.625rem] px-3.5 py-1.5 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring motion-reduce:transition-none',
              active ? 'bg-surface text-primary-700 shadow-sm ring-1 ring-primary-100 dark:bg-surface-raised dark:text-primary-300 dark:ring-line' : 'text-fg-muted hover:text-fg',
            )}
          >
            {item.label}
          </button>
        )
      })}
    </div>
  )
}
