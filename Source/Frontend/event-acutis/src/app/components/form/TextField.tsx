import { useId, useState, type InputHTMLAttributes, type ReactNode, type Ref } from 'react'
import { Eye, EyeOff } from 'lucide-react'
import { cn } from '@app/utilities/cn'
import { describedBy, FieldShell, fieldBase, fieldBorder, fieldHeight } from './FieldShell'

export interface TextFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'className' | 'size'> {
  label?: string
  hint?: string
  error?: string
  hideLabel?: boolean
  startIcon?: ReactNode
  endAdornment?: ReactNode
  ref?: Ref<HTMLInputElement>
}

/**
 * Single-line input: text, email, tel, url, search, number, date, time, datetime-local and password (with a show / hide toggle).
 * It forwards `register()` props, so it works with react-hook-form directly; `FormTextField` in `bound.tsx` is the Controller version.
 */
export function TextField({ label, hint, error, hideLabel, startIcon, endAdornment, type = 'text', id, required, ref, ...rest }: TextFieldProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const [shown, setShown] = useState(false)
  const isPassword = type === 'password'

  return (
    <FieldShell id={fieldId} label={label} required={required} hint={hint} error={error} hideLabel={hideLabel}>
      <div className="relative">
        {startIcon && <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-fg-subtle">{startIcon}</span>}
        <input
          ref={ref}
          id={fieldId}
          type={isPassword && shown ? 'text' : type}
          required={required}
          aria-invalid={error ? true : undefined}
          aria-describedby={describedBy(fieldId, error, hint)}
          className={cn(fieldBase, fieldHeight, fieldBorder(error), startIcon && 'pl-10', (isPassword || endAdornment) && 'pr-10')}
          {...rest}
        />
        {isPassword ? (
          <button id={`${fieldId}Toggle`} type="button" aria-label={shown ? 'Hide Password' : 'Show Password'} onClick={() => { setShown((v) => !v) }} className="absolute inset-y-0 right-3 flex items-center text-fg-subtle hover:text-fg">
            {shown ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
          </button>
        ) : (
          endAdornment && <span className="absolute inset-y-0 right-3 flex items-center text-fg-subtle">{endAdornment}</span>
        )}
      </div>
    </FieldShell>
  )
}
