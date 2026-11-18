import { useId, useState, type InputHTMLAttributes, type KeyboardEvent, type ReactNode, type Ref } from 'react'
import { CalendarDays, Clock, Eye, EyeOff, Hash, Link, Lock, Mail, Phone, Search } from 'lucide-react'
import { cn } from '@app/utilities/cn'
import { applyInputFormat, type InputFormat } from '@app/utilities/inputFormat'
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

/**
 * Single-line input: text, email, tel, url, search, number, date, time, datetime-local and password (with a show / hide toggle).
 * It forwards `register()` props, so it works with react-hook-form directly; `FormTextField` in `bound.tsx` is the Controller version.
 */
export function TextField({ label, hint, error, hideLabel, startIcon: startIconProp, endAdornment, startSymbol, endSymbol, inputFormat, type = 'text', id, required, ref, size = 'md', action, onChange, onKeyDown, onKeyUp, onBlur, maxLength, inputMode, ...rest }: TextFieldProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const [shown, setShown] = useState(false)
  const isPassword = type === 'password'
  const [capsLock, setCapsLock] = useState(false)
  const trackCaps = (e: KeyboardEvent<HTMLInputElement>) => { if (isPassword) setCapsLock(e.getModifierState('CapsLock')) }
  const shownHint = capsLock ? 'Caps Lock is on' : hint
  const startIcon = startSymbol ? <span className="text-[15px] font-semibold">{startSymbol}</span> : startIconProp === undefined ? TYPE_ICON[type] : startIconProp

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
          className={cn(fieldBase, fieldHeight(size), fieldBorder(error), startIcon && 'pl-10', (isPassword || endAdornment) && 'pr-10', endSymbol && !isPassword && !endAdornment && 'pr-12')}
          maxLength={inputFormat === 'phone' || inputFormat === 'zip' ? undefined : maxLength}
          inputMode={inputFormat ? 'numeric' : inputMode}
          onChange={(e) => { if (inputFormat) e.target.value = applyInputFormat(inputFormat, e.target.value); onChange?.(e) }}
          onKeyDown={(e) => { trackCaps(e); onKeyDown?.(e) }}
          onKeyUp={(e) => { trackCaps(e); onKeyUp?.(e) }}
          onBlur={(e) => { setCapsLock(false); onBlur?.(e) }}
          {...rest}
        />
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
