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
  /** `NativeSelect` only: the heading of the option group (`<optgroup>`) the option is listed under; options of one group are kept together in their order. */
  group?: string
}

export interface NativeSelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'className'> {
  label?: string
  /** Hide the label visually (still read by a screen reader) and reserve no message line: a select inside a table cell. */
  hideLabel?: boolean
  hint?: string
  error?: string
  options: Option[]
  placeholder?: string
  /** Icon at the start of the field, as in `TextField`. */
  startIcon?: ReactNode
  ref?: Ref<HTMLSelectElement>
}

/** The options split into runs that share a `group` (an option without one stays ungrouped), in their order. */
const groupOptions = (options: Option[]): { group: string | undefined; options: Option[] }[] => {
  const parts: { group: string | undefined; options: Option[] }[] = []
  for (const option of options) {
    const last = parts[parts.length - 1]
    if (last && last.group === option.group) last.options.push(option)
    else parts.push({ group: option.group, options: [option] })
  }
  return parts
}

const renderOption = (o: Option) => <option key={o.value} value={o.value} disabled={o.disabled}>{o.label}</option>

/** The browser's own select, styled: best on a phone and for short lists. Use `Select` for search and long lists. */
export function NativeSelect({ label, hideLabel, hint, error, options, placeholder, startIcon, id, required, ref, ...rest }: NativeSelectProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  return (
    <FieldShell id={fieldId} label={label} required={required} hint={hint} error={error} hideLabel={hideLabel}>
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
          {groupOptions(options).flatMap((part) => (part.group === undefined
            ? part.options.map(renderOption)
            : [<optgroup key={`group-${part.group}`} label={part.group}>{part.options.map(renderOption)}</optgroup>]))}
        </select>
        <ChevronDown className="pointer-events-none absolute inset-y-0 right-3 my-auto size-4 text-fg-subtle" aria-hidden />
      </div>
    </FieldShell>
  )
}
