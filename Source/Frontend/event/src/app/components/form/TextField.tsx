import { useEffect, useId, useRef, useState, type InputHTMLAttributes, type KeyboardEvent, type MouseEvent, type ReactNode, type Ref } from 'react'
import { CalendarDays, Clock, Eye, EyeOff, Hash, Link, Lock, Mail, Phone, Search } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { toUsDate } from '@app/utilities/dateFormat'
import { applyInputFormat, type InputFormat } from '@app/utilities/inputFormat'
import { DatePickerPopup } from './DatePickerPopup'
import { TimePickerPopup } from './TimePickerPopup'
import { describedBy, FieldShell, fieldBase, fieldBorder, fieldHeight } from './FieldShell'

export interface TextFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'className' | 'size'> {
  label?: string
  hint?: string
  /** Help text shown in a tooltip from an info icon beside the label, instead of a line under the field. */
  info?: string
  error?: string
  hideLabel?: boolean
  /** `md` is 36 px high (default), `lg` 48 px. */
  size?: 'md' | 'lg'
  /** A control at the end of the line under the field, beside its hint or error. */
  action?: ReactNode
  /** Icon at the start of the field. Left out, the input type picks one (email, password, tel, url, search, number, date, time); `null` shows none. */
  startIcon?: ReactNode
  endAdornment?: ReactNode
  /** A short text at the start of the field instead of the icon: a currency symbol (`$`). A `type="number"` price or amount field passes it so the default `#` icon gives way. */
  startSymbol?: string
  /** A short text at the end of the field: a unit or a percent sign (`%`, `USD`, `km`). */
  endSymbol?: string
  /** Restricts and shapes what is typed or pasted: `phone` is `(999) 999-9999`, `zip` is `12345` or `12345-6789`, `digits` keeps digits only. The field gets a numeric keypad; `phone` and `zip` set no `maxLength` (the format cuts the text, so a long pasted number is not clipped before it is shaped), `digits` keeps the `maxLength` given. */
  inputFormat?: InputFormat
  ref?: Ref<HTMLInputElement>
}

const TYPE_ICON: Partial<Record<string, ReactNode>> = {
  email: <Mail className="size-4" />,
  password: <Lock className="size-4" />,
  tel: <Phone className="size-4" />,
  url: <Link className="size-4" />,
  search: <Search className="size-4" />,
  number: <Hash className="size-4" />,
  date: <CalendarDays className="size-4" />,
  'datetime-local': <CalendarDays className="size-4" />,
  time: <Clock className="size-4" />,
}

/** The input types that open a browser calendar or clock. */
/** Sets the value of an input the way typing does, so React's onChange (and `register()`) run exactly as for a typed date. */
function setInputValue(input: HTMLInputElement, value: string) {
  Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')?.set?.call(input, value)
  input.dispatchEvent(new Event('input', { bubbles: true }))
}

const PICKER_TYPES: ReadonlySet<string> = new Set(['date', 'datetime-local', 'time'])

/**
 * Single-line input: text, email, tel, url, search, number, date, time, datetime-local and password (with a show / hide toggle).
 * It forwards `register()` props, so it works with react-hook-form directly; `FormTextField` in `bound.tsx` is the Controller version.
 */
export function TextField({ label, hint, info, error, hideLabel, startIcon: startIconProp, endAdornment, startSymbol, endSymbol, inputFormat, type = 'text', id, required, ref, size = 'md', action, onChange, onClick, onKeyDown, onKeyUp, onBlur, maxLength, inputMode, value, ...rest }: TextFieldProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const [shown, setShown] = useState(false)
  const isPassword = type === 'password'
  const [capsLock, setCapsLock] = useState(false)
  const trackCaps = (e: KeyboardEvent<HTMLInputElement>) => { if (isPassword) setCapsLock(e.getModifierState('CapsLock')) }
  const shownHint = capsLock ? 'Caps Lock is on' : hint
  const isPicker = PICKER_TYPES.has(type)
  const isDate = type === 'date'
  const isTime = type === 'time'
  const locked = Boolean(rest.readOnly) || Boolean(rest.disabled)
  /** A date field shows the US form `MM/dd/yyyy` (`12/01/2026`, owner request 2026-12-04), the same in every browser; the value it holds stays `yyyy-MM-dd`. */
  const isoValue = typeof value === 'string' ? value : ''
  const shownValue = isDate ? toUsDate(isoValue) : value
  const [times, setTimes] = useState<{ value: string; min?: string; max?: string; step?: number; up: boolean } | null>(null)
  const wrapRef = useRef<HTMLDivElement>(null)
  const inputEl = useRef<HTMLInputElement | null>(null)
  const [calendar, setCalendar] = useState<{ value: string; min?: string; max?: string; up: boolean } | null>(null)
  useEffect(() => {
    if (!calendar && !times) return
    const onPointer = (e: PointerEvent) => { if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) { setCalendar(null); setTimes(null) } }
    document.addEventListener('pointerdown', onPointer)
    return () => { document.removeEventListener('pointerdown', onPointer) }
  }, [calendar, times])
  /** A date field opens the app's own calendar (the browser's popup cannot be styled); time fields keep the browser's picker. */
  const toggleCalendar = (input: HTMLInputElement) => {
    inputEl.current = input
    if (calendar) { setCalendar(null); return }
    const rect = input.getBoundingClientRect()
    const below = window.innerHeight - rect.bottom
    setCalendar({ value: isoValue, min: input.min || undefined, max: input.max || undefined, up: below < 340 && rect.top > below })
  }
  /** A time field opens the app's own hour and minute list; its parts take effect at once and the list closes from Done, outside or Escape. */
  const toggleTimes = (input: HTMLInputElement) => {
    inputEl.current = input
    if (times) { setTimes(null); return }
    const rect = input.getBoundingClientRect()
    const below = window.innerHeight - rect.bottom
    setTimes({ value: input.value, min: input.min || undefined, max: input.max || undefined, step: input.step ? Number(input.step) : undefined, up: below < 280 && rect.top > below })
  }
  const chooseTime = (value: string) => {
    if (inputEl.current) setInputValue(inputEl.current, value)
  }
  const closeTimes = () => { setTimes(null); inputEl.current?.focus() }
  const chooseDate = (iso: string) => {
    if (inputEl.current) { setInputValue(inputEl.current, iso); inputEl.current.focus() }
    setCalendar(null)
  }
  // A date or time field shows its icon at the end (where the browser's own button was); every other type keeps it at the start.
  const startIcon = startSymbol ? <span className="text-[15px] font-semibold">{startSymbol}</span> : startIconProp === undefined ? (isPicker ? undefined : TYPE_ICON[type]) : startIconProp
  const pickerIcon = isPicker && startIconProp === undefined ? TYPE_ICON[type] : undefined
  // The browser opens its calendar only from its small button; a click anywhere in the field opens it here.
  const openPicker = (e: MouseEvent<HTMLInputElement>) => {
    onClick?.(e)
    if (!isPicker || locked) return
    if (isDate) toggleCalendar(e.currentTarget)
    else if (isTime) toggleTimes(e.currentTarget)
    else e.currentTarget.showPicker()
  }

  return (
    <FieldShell id={fieldId} label={label} required={required} hint={shownHint} info={info} error={error} hideLabel={hideLabel} large={size === 'lg'} action={action}>
      <div ref={wrapRef} className="relative" onKeyDown={(e) => { if ((calendar || times) && e.key === 'Escape') { e.stopPropagation(); setCalendar(null); setTimes(null); inputEl.current?.focus() } }}>
        {startIcon && <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-fg-subtle">{startIcon}</span>}
        <input
          ref={ref}
          id={fieldId}
          type={isPassword && shown ? 'text' : isDate ? 'text' : type}
          readOnly={isDate || rest.readOnly}
          value={shownValue}
          required={required}
          aria-invalid={error ? true : undefined}
          aria-describedby={describedBy(fieldId, error, shownHint)}
          className={cn(fieldBase, fieldHeight(size), fieldBorder(error), startIcon && 'pl-10', (isPassword || endAdornment || pickerIcon) && 'pr-10', endSymbol && !isPassword && !endAdornment && 'pr-12', isPicker && 'cursor-pointer accent-primary-600 dark:accent-primary-400 [&::-webkit-calendar-picker-indicator]:hidden')}
          maxLength={inputFormat === 'phone' || inputFormat === 'zip' ? undefined : maxLength}
          inputMode={inputFormat && inputFormat !== 'alphanumeric' ? 'numeric' : inputMode}
          onChange={(e) => { if (inputFormat) e.target.value = applyInputFormat(inputFormat, e.target.value); onChange?.(e) }}
          onClick={openPicker}
          onKeyDown={(e) => { trackCaps(e); onKeyDown?.(e); if (isDate && !locked && (e.key === 'Enter' || e.key === ' ')) { e.preventDefault(); toggleCalendar(e.currentTarget) } else if ((isDate || isTime) && e.altKey && e.key === 'ArrowDown' && !locked) { e.preventDefault(); if (isDate) toggleCalendar(e.currentTarget); else toggleTimes(e.currentTarget) } }}
          onKeyUp={(e) => { trackCaps(e); onKeyUp?.(e) }}
          onBlur={(e) => { setCapsLock(false); onBlur?.(e) }}
          {...rest}
        />
        {calendar && <DatePickerPopup id={fieldId} value={calendar.value} min={calendar.min} max={calendar.max} openUp={calendar.up} onSelect={chooseDate} onClear={() => { chooseDate('') }} />}
        {times && <TimePickerPopup id={fieldId} value={times.value} min={times.min} max={times.max} step={times.step} openUp={times.up} onChange={chooseTime} onClear={() => { chooseTime('') }} onClose={closeTimes} />}
        {pickerIcon && <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-primary-600 dark:text-primary-300">{pickerIcon}</span>}
        {isPassword ? (
          <button id={`${fieldId}Toggle`} type="button" aria-label={shown ? 'Hide Password' : 'Show Password'} onClick={() => { setShown((v) => !v) }} className="absolute inset-y-0 right-0 flex w-10 items-center justify-center rounded-md text-fg-muted hover:text-fg">
            {shown ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
          </button>
        ) : (
          (endAdornment ?? endSymbol) && <span className="absolute inset-y-0 right-3 flex items-center text-sm font-semibold text-fg-subtle">{endAdornment ?? endSymbol}</span>
        )}
      </div>
    </FieldShell>
  )
}
