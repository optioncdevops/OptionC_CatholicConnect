import { useRef, type KeyboardEvent } from 'react'
import { cn } from '@app/utilities/cn'

export interface SegmentedItem<K extends string = string> {
  key: K
  /** Id of the option button (`segHistory`). */
  id?: string
  label: string
}

export interface SegmentedControlProps<K extends string> {
  /** Id of the control (`segHistoryAndNotes`). */
  id?: string
  /** Accessible name of the group. */
  label: string
  items: SegmentedItem<K>[]
  value: K
  onChange: (key: K) => void
}

/** A small pill with two or three exclusive options (the radio-group pattern: one tab stop, Arrow keys move and select). It switches what a section shows without being tab navigation. */
export function SegmentedControl<K extends string>({ id, label, items, value, onChange }: SegmentedControlProps<K>) {
  const buttons = useRef<(HTMLButtonElement | null)[]>([])
  const move = (from: number, step: number) => {
    const index = (from + step + items.length) % items.length
    const next = items[index]
    if (!next) return
    onChange(next.key)
    buttons.current[index]?.focus()
  }
  const onKeyDown = (event: KeyboardEvent, index: number) => {
    if (event.key === 'ArrowRight' || event.key === 'ArrowDown') { event.preventDefault(); move(index, 1) }
    else if (event.key === 'ArrowLeft' || event.key === 'ArrowUp') { event.preventDefault(); move(index, -1) }
  }
  return (
    <div id={id} role="radiogroup" aria-label={label} className="inline-flex w-fit max-w-full gap-1 overflow-x-auto rounded-lg bg-surface-muted p-1">
      {items.map((item, index) => {
        const checked = item.key === value
        return (
          <button
            key={item.key}
            id={item.id}
            ref={(node) => { buttons.current[index] = node }}
            type="button"
            role="radio"
            aria-checked={checked}
            tabIndex={checked ? 0 : -1}
            onClick={() => { onChange(item.key) }}
            onKeyDown={(event) => { onKeyDown(event, index) }}
            className={cn('min-h-9 shrink-0 whitespace-nowrap rounded-md px-4 text-sm font-semibold transition-colors focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none motion-reduce:transition-none', checked ? 'bg-surface text-primary-700 shadow-card dark:bg-surface-raised dark:text-primary-300' : 'text-fg-muted hover:text-fg')}
          >
            {item.label}
          </button>
        )
      })}
    </div>
  )
}
