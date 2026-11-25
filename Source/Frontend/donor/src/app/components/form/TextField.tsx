import { useId, useState, type InputHTMLAttributes, type KeyboardEvent, type MouseEvent, type ReactNode, type Ref } from 'react'
import { CalendarDays, Clock, Eye, EyeOff, Hash, Link, Lock, Mail, Phone, Search } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { applyInputFormat, inputModeOf, type InputFormat } from '@app/utilities/inputFormat'
import { describedBy, FieldShell, fieldBase, fieldBorder, fieldHeight } from './FieldShell'

export interface TextFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'className' | 'size'> {
  label?: string
  hint?: string
  error?: string
  hideLabel?: boolean
  /** `md` is 36 px high (default), `lg` 48 px. */
  size?: 'md' | 'lg'
  /** A control at the end of the line under the field, beside its hint or error. */
  action?: ReactNode
  /** Icon at the start of the field. Left out, the input type picks one (email, password, tel, url, search, number, date, time); `null` shows none. */
  startIcon?: ReactNode
  endAdornment?: ReactNode
  /** A short text at the start of the field instead of the icon: a currency symbol (`$`). An amount field (`inputFormat="money"`) passes it so the default `#` icon gives way. */
  startSymbol?: string
  /** A short text at the end of the field: a unit or a percent sign (`%`, `USD`, `km`). */
  endSymbol?: string
  /**
   * Restricts and shapes what is typed or pasted: `phone` is `(999) 999-9999`, `zip` is `12345` or `12345-6789`, `digits` and `integer` keep digits
   * only, `money` keeps digits and one dot with at most two decimals (no `e`, `+`, `-` or letters). The field gets a numeric keypad (`money` a decimal
   * one); `phone` and `zip` set no `maxLength` (the format cuts the text, so a long pasted number is not clipped before it is shaped), the others keep
   * the `maxLength` given. `FormTextField` stores a number for `integer` and `money`.
   */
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
const PICKER_TYPES: ReadonlySet<string> = new Set(['date', 'datetime-local', 'time'])

/**
 * Single-line input: text, email, tel, url, search, number, date, time, datetime-local and password (with a show / hide toggle).
 * It forwards `register()` props, so it works with react-hook-form directly; `FormTextField` in `bound.tsx` is the Controller version.
 */
export function TextField({ label, hint, error, hideLabel, startIcon: startIconProp, endAdornment, startSymbol, endSymbol, inputFormat, type = 'text', id, required, ref, size = 'md', action, onChange, onClick, onKeyDown, onKeyUp, onBlur, maxLength, inputMode, ...rest }: TextFieldProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const [shown, setShown] = useState(false)
  const isPassword = type === 'password'
  const [capsLock, setCapsLock] = useState(false)
  const trackCaps = (e: KeyboardEvent<HTMLInputElement>) => { if (isPassword) setCapsLock(e.getModifierState('CapsLock')) }
  const shownHint = capsLock ? 'Caps Lock is on' : hint
  const isPicker = PICKER_TYPES.has(type)
  // A date or time field shows its icon at the end (where the browser's own button was); every other type keeps it at the start.
  const startIcon = startSymbol ? <span className="text-[15px] font-semibold">{startSymbol}</span> : startIconProp === undefined ? (isPicker ? undefined : TYPE_ICON[type]) : startIconProp
  const pickerIcon = isPicker && startIconProp === undefined ? TYPE_ICON[type] : undefined
  // The browser opens its calendar only from its small button; a click anywhere in the field opens it here.
  const openPicker = (e: MouseEvent<HTMLInputElement>) => {
    onClick?.(e)
    if (isPicker && !e.currentTarget.readOnly && !e.currentTarget.disabled) e.currentTarget.showPicker()
  }

  return (
    <FieldShell id={fieldId} label={label} required={required} hint={shownHint} error={error} hideLabel={hideLabel} large={size === 'lg'} action={action}>
      <div className="relative">
        {startIcon && <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-fg-subtle">{startIcon}</span>}
        <input
          ref={ref}
          id={fieldId}
          type={isPassword && shown ? 'text' : type}
          required={required}
          aria-invalid={error ? true : undefined}
          aria-describedby={describedBy(fieldId, error, shownHint)}
          className={cn(fieldBase, fieldHeight(size), fieldBorder(error), startIcon && 'pl-10', (isPassword || endAdornment || pickerIcon) && 'pr-10', endSymbol && !isPassword && !endAdornment && 'pr-12', isPicker && 'cursor-pointer [&::-webkit-calendar-picker-indicator]:hidden')}
          maxLength={inputFormat === 'phone' || inputFormat === 'zip' ? undefined : maxLength}
          inputMode={inputFormat ? inputModeOf(inputFormat) : inputMode}
          onChange={(e) => { if (inputFormat) e.target.value = applyInputFormat(inputFormat, e.target.value); onChange?.(e) }}
          onClick={openPicker}
          onKeyDown={(e) => { trackCaps(e); onKeyDown?.(e) }}
          onKeyUp={(e) => { trackCaps(e); onKeyUp?.(e) }}
          onBlur={(e) => { setCapsLock(false); onBlur?.(e) }}
          {...rest}
        />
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
