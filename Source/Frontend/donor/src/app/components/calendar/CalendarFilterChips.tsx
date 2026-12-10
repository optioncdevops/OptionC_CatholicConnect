import { cn } from '@app/utilities/cn'
import { CALENDAR_TONE_DOT, type CalendarTone } from './calendarTones'

export interface CalendarFilterChip {
  key: string
  label: string
  tone: CalendarTone
  /** A count shown after the label (the entries of the kind in the shown range). */
  count?: number
}

export interface CalendarFilterChipsProps {
  /** Id of the group (`filterCategories`): the All chip is `{id}All`, a chip `{id}{key}`. */
  id?: string
  /** The accessible name of the group. */
  label: string
  chips: CalendarFilterChip[]
  /** The keys of the chips that are on. */
  value: string[]
  onChange: (keys: string[]) => void
}

/**
 * Toggle chips that filter the kinds of entries of a calendar, each with its colour dot (so they also serve as the legend), plus an All chip that turns every
 * kind on. A chip is a toggle button (`aria-pressed`).
 */
export function CalendarFilterChips({ id, label, chips, value, onChange }: CalendarFilterChipsProps) {
  const on = new Set(value)
  const all = chips.every((chip) => on.has(chip.key))
  const chipClass = (pressed: boolean) =>
    cn(
      'inline-flex min-h-8 items-center gap-1.5 rounded-full px-3 py-1 text-xs font-medium ring-1 ring-inset transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring',
      pressed ? 'bg-surface text-fg ring-line-strong shadow-card' : 'bg-surface-muted text-fg-subtle ring-line hover:text-fg',
    )
  const toggle = (key: string) => {
    onChange(on.has(key) ? value.filter((item) => item !== key) : [...value, key])
  }

  return (
    <div id={id} role="group" aria-label={label} className="flex flex-wrap items-center gap-2">
      <button id={id ? `${id}All` : undefined} type="button" aria-pressed={all} className={chipClass(all)} onClick={() => { onChange(chips.map((chip) => chip.key)) }}>
        All
      </button>
      {chips.map((chip) => {
        const pressed = on.has(chip.key)
        return (
          <button key={chip.key} id={id ? `${id}${chip.key}` : undefined} type="button" aria-pressed={pressed} className={chipClass(pressed)} onClick={() => { toggle(chip.key) }}>
            <span aria-hidden className={cn('size-2.5 rounded-full', CALENDAR_TONE_DOT[chip.tone], !pressed && 'opacity-40')} />
            {chip.label}
            {chip.count !== undefined && <span className="text-fg-subtle tabular-nums">{chip.count}</span>}
          </button>
        )
      })}
    </div>
  )
}
