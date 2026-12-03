import { useEffect, useRef, useState, type KeyboardEvent } from 'react'
import { Button } from '@app/components/ui/Button'
import { cn } from '@app/utilities/cn'

export interface TimePickerPopupProps {
  /** Id of the time field; the controls get this id plus `Hour{n}`, `Minute{n}`, `Period{AM|PM}`, `Clear`, `Now` or `Done`. */
  id: string
  /** The field's current value, `HH:mm` or empty. */
  value: string
  /** Earliest and latest time that can be chosen, `HH:mm` (the field's `min` and `max`). */
  min?: string
  max?: string
  /** The field's `step` in seconds; the minute list steps by it when it is a whole number of minutes (default every minute). */
  step?: number
  /** Open above the field instead of below it. */
  openUp: boolean
  /** Called with the new `HH:mm` value as soon as a part is chosen (no Apply step). */
  onChange: (value: string) => void
  onClear: () => void
  onClose: () => void
}

const TIME_PATTERN = /^(\d{2}):(\d{2})/
const two = (n: number) => String(n).padStart(2, '0')

/** Hour and minute of an `HH:mm` text, or null when it is empty or not a time. */
function parseTime(value: string): { hour: number; minute: number } | null {
  const match = TIME_PATTERN.exec(value)
  if (!match) return null
  const hour = Number(match[1])
  const minute = Number(match[2])
  return hour <= 23 && minute <= 59 ? { hour, minute } : null
}

/** Whether the browser's own time fields show a 12-hour clock with AM and PM; the list follows it. */
const uses12Hour = (): boolean => new Intl.DateTimeFormat(undefined, { hour: 'numeric' }).resolvedOptions().hour12 === true

interface ColumnProps {
  label: string
  items: { key: string; text: string; selected: boolean; disabled: boolean; id: string; onPick: () => void }[]
}

/** One scrolling list (hours, minutes or AM / PM): the chosen entry in the brand colour, hover tint, disabled entries struck through; Up and Down move between entries. */
function Column({ label, items }: ColumnProps) {
  const listRef = useRef<HTMLDivElement>(null)
  const selectedKey = items.find((item) => item.selected)?.key

  useEffect(() => {
    const list = listRef.current
    const target = selectedKey === undefined ? null : list?.querySelector<HTMLElement>(`[data-key="${selectedKey}"]`)
    if (list && target) list.scrollTop = target.offsetTop - list.clientHeight / 2 + target.clientHeight / 2
  }, [selectedKey])

  const onKey = (e: KeyboardEvent<HTMLDivElement>) => {
    if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') return
    e.preventDefault()
    const buttons = Array.from(e.currentTarget.querySelectorAll<HTMLButtonElement>('button:not([disabled])'))
    const index = buttons.findIndex((button) => button === document.activeElement)
    buttons[Math.max(0, Math.min(buttons.length - 1, index + (e.key === 'ArrowDown' ? 1 : -1)))]?.focus()
  }

  return (
    <div ref={listRef} role="listbox" aria-label={label} onKeyDown={onKey} className="relative flex max-h-48 min-w-0 flex-1 flex-col gap-px overflow-y-auto p-0.5 [scrollbar-width:thin]">
      {items.map((item) => (
        <button
          key={item.key}
          type="button"
          role="option"
          id={item.id}
          data-key={item.key}
          aria-selected={item.selected}
          disabled={item.disabled}
          tabIndex={item.selected || (selectedKey === undefined && item === items[0]) ? 0 : -1}
          onClick={item.onPick}
          className={cn(
            'h-8 w-full shrink-0 cursor-pointer rounded-md text-sm transition-colors focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:outline-none motion-reduce:transition-none',
            item.selected ? 'bg-primary-600 font-semibold text-white hover:bg-primary-700 dark:bg-primary-500 dark:hover:bg-primary-600' : 'text-fg hover:bg-primary-50 dark:hover:bg-primary-950',
            item.disabled && 'cursor-not-allowed text-fg-subtle line-through opacity-50 hover:bg-transparent dark:hover:bg-transparent',
          )}
        >
          {item.text}
        </button>
      ))}
    </div>
  )
}

/**
 * The list that opens from a time field: hours, minutes and, on a 12-hour clock, AM / PM, side by side. A part takes effect as soon as it is chosen (the field changes at once, no Apply
 * step); the list stays open so the other parts can follow, and closes with Done, a click outside or Escape. Times outside `min` and `max` are struck through and disabled.
 * It only reports a value: the field decides what to do with it.
 */
export function TimePickerPopup({ id, value, min, max, step, openUp, onChange, onClear, onClose }: TimePickerPopupProps) {
  const twelve = uses12Hour()
  const [current, setCurrent] = useState(parseTime(value))
  const minuteStep = step !== undefined && step >= 60 && step % 60 === 0 ? step / 60 : 1
  const outOfRange = (hour: number, minute: number) => {
    const text = `${two(hour)}:${two(minute)}`
    return (min !== undefined && min !== '' && text < min.slice(0, 5)) || (max !== undefined && max !== '' && text > max.slice(0, 5))
  }

  const commit = (hour: number, minute: number) => {
    setCurrent({ hour, minute })
    onChange(`${two(hour)}:${two(minute)}`)
  }
  const hour24 = current?.hour ?? 0
  const minute = current?.minute ?? 0
  const pm = hour24 >= 12

  const hours = Array.from({ length: 24 }, (_, h) => h)
    .filter((h) => !twelve || (pm ? h >= 12 : h < 12))
    .map((h) => ({
      key: String(h),
      text: twelve ? String(h % 12 === 0 ? 12 : h % 12) : two(h),
      selected: current?.hour === h,
      disabled: outOfRange(h, minute),
      id: `${id}Hour${two(h)}`,
      onPick: () => { commit(h, minute) },
    }))
  const minutes = Array.from({ length: Math.ceil(60 / minuteStep) }, (_, i) => i * minuteStep).map((m) => ({
    key: String(m),
    text: two(m),
    selected: current?.minute === m,
    disabled: outOfRange(hour24, m),
    id: `${id}Minute${two(m)}`,
    onPick: () => { commit(hour24, m) },
  }))
  const periods = (['AM', 'PM'] as const).map((p) => ({
    key: p,
    text: p,
    selected: current !== null && (p === 'PM') === pm,
    disabled: outOfRange(p === 'PM' ? (hour24 % 12) + 12 : hour24 % 12, minute),
    id: `${id}Period${p}`,
    onPick: () => { commit(p === 'PM' ? (hour24 % 12) + 12 : hour24 % 12, minute) },
  }))

  const now = () => {
    const date = new Date()
    commit(date.getHours(), Math.floor(date.getMinutes() / minuteStep) * minuteStep)
  }

  return (
    <div
      id={`${id}Times`}
      role="dialog"
      aria-label="Choose Time"
      className={cn('absolute left-0 z-40 w-56 animate-pop-in rounded-lg border border-line bg-surface-raised p-2 shadow-pop', openUp ? 'bottom-full mb-1' : 'top-full mt-1')}
    >
      <div className="flex gap-1">
        <Column label="Hour" items={hours} />
        <Column label="Minute" items={minutes} />
        {twelve && <div className="w-14 shrink-0"><Column label="AM Or PM" items={periods} /></div>}
      </div>
      <div className="mt-1 flex items-center justify-between border-t border-line pt-1.5">
        <Button id={`${id}Clear`} variant="ghost" size="xs" onClick={() => { setCurrent(null); onClear() }}>Clear</Button>
        <Button id={`${id}Now`} variant="ghost" size="xs" disabled={outOfRange(new Date().getHours(), new Date().getMinutes())} onClick={now}>Now</Button>
        <Button id={`${id}Done`} variant="ghost" size="xs" onClick={onClose}>Done</Button>
      </div>
    </div>
  )
}
