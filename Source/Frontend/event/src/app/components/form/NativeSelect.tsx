import { useId, type ReactNode, type Ref, type SelectHTMLAttributes } from 'react'
import { ChevronDown } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { describedBy, FieldShell, fieldBase, fieldBorder, fieldHeight } from './FieldShell'

export interface Option<V extends string = string> {
  value: V
  /** Id of this option's control in a checkbox, radio or segmented group; without it the group's id plus the value is used. */
  id?: string
  label: string
  disabled?: boolean
  description?: string
}

export interface NativeSelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'className'> {
  label?: string
  hint?: string
  error?: string
  options: Option[]
  placeholder?: string
  /** Icon at the start of the field, as in `TextField`. */
  startIcon?: ReactNode
  ref?: Ref<HTMLSelectElement>
}

/** The browser's own select, styled: best on a phone and for short lists. Use `Select` for search and long lists. */
export function NativeSelect({ label, hint, error, options, placeholder, startIcon, id, required, ref, ...rest }: NativeSelectProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  return (
    <FieldShell id={fieldId} label={label} required={required} hint={hint} error={error}>
      <div className="relative">
        {startIcon && <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-fg-subtle">{startIcon}</span>}
        <select
          ref={ref}
          id={fieldId}
          required={required}
          aria-invalid={error ? true : undefined}
          aria-describedby={describedBy(fieldId, error, hint)}
          className={cn(fieldBase, fieldHeight(), fieldBorder(error), startIcon && 'pl-10', 'appearance-none pr-9')}
          {...rest}
        >
          {placeholder && <option value="">{placeholder}</option>}
          {options.map((o) => <option key={o.value} value={o.value} disabled={o.disabled}>{o.label}</option>)}
        </select>
        <ChevronDown className="pointer-events-none absolute inset-y-0 right-3 my-auto size-4 text-fg-subtle" aria-hidden />
      </div>
    </FieldShell>
  )
}
