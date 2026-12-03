import { useEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import { addMonths, buildMonthGrid, formatIsoDate, longDate, monthTitle, parseIsoDate, weekdayNames } from '@app/components/calendar'
import { ChevronLeft, ChevronRight } from '@app/components/icons/fontAwesome'
import { Button } from '@app/components/ui/Button'
import { IconButton } from '@app/components/ui/IconButton'
import { cn } from '@app/utilities/cn'

export interface DatePickerPopupProps {
  /** Id of the date field; the controls get this id plus `Previous`, `Next`, `Today`, `Clear` or `Day{yyyy-MM-dd}`. */
  id: string
  /** The field's current value, `yyyy-MM-dd` or empty. */
  value: string
  /** Earliest and latest day that can be chosen, `yyyy-MM-dd` (the field's `min` and `max`). */
  min?: string
  max?: string
  /** Open above the field instead of below it. */
  openUp: boolean
  onSelect: (iso: string) => void
  onClear: () => void
}

const DAY_STEP: Record<string, number> = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 }

/** Local date of an `yyyy-MM-dd` text moved by `days`; built from numbers, so no time zone shifts it. */
function shiftDay(iso: string, days: number): string {
  const parts = parseIsoDate(iso)
  return parts ? formatIsoDate(new Date(parts.year, parts.month - 1, parts.day + days)) : iso
}

/** First day of the month of an `yyyy-MM-dd` text, or of today when the text is not a real day. */
function monthOf(iso: string): Date {
  const parts = parseIsoDate(iso)
  return parts ? new Date(parts.year, parts.month - 1, 1) : new Date(new Date().getFullYear(), new Date().getMonth(), 1)
}

/**
 * The calendar that opens from a date field: month and year with Previous / Next, weekday headings, a grid of days (the chosen day in the brand colour, today outlined, days of
 * the neighbouring months muted, days outside `min` and `max` struck through and disabled) and Today / Clear. Arrow keys move between days, Page Up / Page Down between months,
 * Enter or Space chooses a day and Escape closes it. It only reports a choice: the field decides what the value becomes.
 */
export function DatePickerPopup({ id, value, min, max, openUp, onSelect, onClear }: DatePickerPopupProps) {
  const todayIso = formatIsoDate(new Date())
  const [focusIso, setFocusIso] = useState(parseIsoDate(value) ? value : todayIso)
  const [month, setMonth] = useState(() => monthOf(parseIsoDate(value) ? value : todayIso))
  const gridRef = useRef<HTMLDivElement>(null)
  const moved = useRef(false)
  const weeks = useMemo(() => buildMonthGrid(month, 0), [month])
  const outOfRange = (iso: string) => (min !== undefined && min !== '' && iso < min) || (max !== undefined && max !== '' && iso > max)
  const todayBlocked = outOfRange(todayIso)

  /** The day that takes the Tab stop: the focused day when it is on screen, else the first day of the month. */
  const stopIso = weeks.flat().some((day) => day.inMonth && day.iso === focusIso) ? focusIso : formatIsoDate(month)

  useEffect(() => {
    if (!moved.current) return
    moved.current = false
    gridRef.current?.querySelector<HTMLElement>(`[data-iso="${focusIso}"]`)?.focus()
  }, [focusIso, month])

  const moveTo = (iso: string) => {
    moved.current = true
    setFocusIso(iso)
    setMonth(monthOf(iso))
  }

  const onGridKey = (e: KeyboardEvent<HTMLDivElement>) => {
    const step = DAY_STEP[e.key]
    if (step !== undefined) { e.preventDefault(); moveTo(shiftDay(stopIso, step)); return }
    if (e.key === 'PageUp' || e.key === 'PageDown') {
      e.preventDefault()
      const target = addMonths(monthOf(stopIso), e.key === 'PageUp' ? -1 : 1)
      const day = parseIsoDate(stopIso)?.day ?? 1
      moveTo(formatIsoDate(new Date(target.getFullYear(), target.getMonth(), Math.min(day, new Date(target.getFullYear(), target.getMonth() + 1, 0).getDate()))))
    }
  }

  return (
    <div
      id={`${id}Calendar`}
      role="dialog"
      aria-label="Choose Date"
      className={cn('absolute left-0 z-40 w-[17.5rem] animate-pop-in rounded-lg border border-line bg-surface-raised p-2 shadow-pop', openUp ? 'bottom-full mb-1' : 'top-full mt-1')}
    >
      <div className="mb-1 flex items-center justify-between">
        <IconButton id={`${id}Previous`} label="Previous Month" size="xs" icon={<ChevronLeft className="size-4" />} onClick={() => { setMonth((current) => addMonths(current, -1)) }} />
        <p aria-live="polite" className="text-sm font-semibold text-fg">{monthTitle(month)}</p>
        <IconButton id={`${id}Next`} label="Next Month" size="xs" icon={<ChevronRight className="size-4" />} onClick={() => { setMonth((current) => addMonths(current, 1)) }} />
      </div>
      <div role="grid" aria-label={monthTitle(month)} ref={gridRef} onKeyDown={onGridKey}>
        <div role="row" className="grid grid-cols-7">
          {weekdayNames(0).map((name) => <span key={name} role="columnheader" aria-label={name} className="py-1 text-center text-xs font-medium text-fg-muted">{name.slice(0, 2)}</span>)}
        </div>
        {weeks.map((week) => (
          <div key={week[0]?.iso} role="row" className="grid grid-cols-7">
            {week.map((day) => {
              const selected = day.iso === value
              const today = day.iso === todayIso
              const blocked = outOfRange(day.iso)
              return (
                <div key={day.iso} role="gridcell" className="flex justify-center p-px">
                  <button
                    type="button"
                    id={`${id}Day${day.iso}`}
                    data-iso={day.iso}
                    tabIndex={day.iso === stopIso ? 0 : -1}
                    disabled={blocked}
                    aria-label={longDate(day.iso)}
                    aria-pressed={selected}
                    aria-current={today ? 'date' : undefined}
                    onClick={() => { onSelect(day.iso) }}
                    className={cn(
                      'size-8 cursor-pointer rounded-md text-sm transition-colors focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:outline-none motion-reduce:transition-none',
                      selected
                        ? 'bg-primary-600 font-semibold text-white hover:bg-primary-700 dark:bg-primary-500 dark:hover:bg-primary-600'
                        : cn(day.inMonth ? 'text-fg' : 'text-fg-subtle', 'hover:bg-primary-50 dark:hover:bg-primary-950', today && 'font-semibold text-primary-700 ring-1 ring-primary-500 ring-inset dark:text-primary-300'),
                      blocked && 'cursor-not-allowed text-fg-subtle line-through opacity-50 hover:bg-transparent dark:hover:bg-transparent',
                    )}
                  >
                    {day.day}
                  </button>
                </div>
              )
            })}
          </div>
        ))}
      </div>
      <div className="mt-1 flex items-center justify-between border-t border-line pt-1.5">
        <Button id={`${id}Clear`} variant="ghost" size="xs" onClick={onClear}>Clear</Button>
        <Button id={`${id}Today`} variant="ghost" size="xs" disabled={todayBlocked} onClick={() => { onSelect(todayIso) }}>Today</Button>
      </div>
    </div>
  )
}
