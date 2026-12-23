import { useState } from 'react'
import { cn } from '@app/utilities/cn'
import { CALENDAR_TONE_DOT } from './calendarTones'
import type { CalendarFilterChip, CalendarFilterChipsProps } from './CalendarFilterChips'

const linkClass = 'rounded px-1 text-xs font-semibold text-primary-700 hover:underline focus-visible:outline-2 focus-visible:outline-ring dark:text-primary-300'

/**
 * The kinds of entries of a calendar as a vertical filter and legend. The kinds with entries are listed first with their count and a bar showing their share;
 * the kinds with none stay folded until asked for. A row is a toggle button (`aria-pressed`): the All button is `{id}All`, the fold `{id}Empty`, a row `{id}{key}`.
 */
export function CalendarLegend({ id, label, chips, value, onChange }: CalendarFilterChipsProps & { id: string }) {
  const [showEmpty, setShowEmpty] = useState(false)
  const on = new Set(value)
  const used = chips.filter((chip) => (chip.count ?? 0) > 0).sort((a, b) => (b.count ?? 0) - (a.count ?? 0))
  const empty = chips.filter((chip) => (chip.count ?? 0) === 0)
  const most = Math.max(1, ...used.map((chip) => chip.count ?? 0))
  const all = chips.every((chip) => on.has(chip.key))
  const toggle = (key: string) => { onChange(on.has(key) ? value.filter((item) => item !== key) : [...value, key]) }

  const row = (chip: CalendarFilterChip) => {
    const pressed = on.has(chip.key)
    return (
      <li key={chip.key}>
        <button
          id={`${id}${chip.key}`}
          type="button"
          aria-pressed={pressed}
          onClick={() => { toggle(chip.key) }}
          className={cn('flex w-full items-center gap-2 rounded-lg px-1.5 py-1.5 text-left transition-colors hover:bg-surface-muted focus-visible:outline-2 focus-visible:outline-ring', !pressed && 'opacity-50')}
        >
          <span aria-hidden className={cn('size-3 shrink-0 rounded', pressed ? CALENDAR_TONE_DOT[chip.tone] : 'ring-1 ring-line-strong ring-inset')} />
          <span className="flex min-w-0 flex-1 flex-col gap-1">
            <span className="truncate text-sm text-fg">{chip.label}</span>
            {(chip.count ?? 0) > 0 && (
              <span aria-hidden className="h-1 overflow-hidden rounded-full bg-surface-muted">
                <span className={cn('block h-full rounded-full', CALENDAR_TONE_DOT[chip.tone])} style={{ width: `${String(((chip.count ?? 0) / most) * 100)}%` }} />
              </span>
            )}
          </span>
          <span className="text-xs font-semibold text-fg-muted tabular-nums">{chip.count}</span>
        </button>
      </li>
    )
  }

  return (
    <section id={id} aria-label={label} className="rounded-2xl border border-line bg-surface p-3 shadow-card">
      <div className="flex items-center justify-between gap-2 px-1 pb-2">
        <h3 className="text-sm font-semibold text-fg">{label}</h3>
        <button id={`${id}All`} type="button" className={linkClass} onClick={() => { onChange(all ? [] : chips.map((chip) => chip.key)) }}>{all ? 'Hide All' : 'Show All'}</button>
      </div>
      <ul className="flex flex-col">
        {used.map(row)}
        {(showEmpty || used.length === 0) && empty.map(row)}
      </ul>
      {used.length > 0 && empty.length > 0 && (
        <button id={`${id}Empty`} type="button" aria-expanded={showEmpty} className={cn(linkClass, 'mt-2')} onClick={() => { setShowEmpty(!showEmpty) }}>
          {showEmpty ? 'Show Fewer' : `Show ${String(empty.length)} More`}
        </button>
      )}
    </section>
  )
}
