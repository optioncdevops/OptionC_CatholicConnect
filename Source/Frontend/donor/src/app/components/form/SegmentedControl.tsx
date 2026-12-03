import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { Option } from '@app/components/formControls'

export interface SegmentedControlProps<V extends string> {
  /** Id of the group (`filterStatus`); each button gets this id plus its value. */
  id?: string
  options: Option<V>[]
  value: V
  onChange: (value: V) => void
  label?: string
}

/** The id of one button: the option's own id, else the group id plus the value. */
const optionId = (groupId: string | undefined, option: Option): string | undefined => option.id ?? (groupId ? `${groupId}${toPascalCase(option.value)}` : undefined)

/** A short either-or choice shown as joined buttons (a filter, a view switch, the preset amounts of Make Donation). */
export function SegmentedControl<V extends string>({ id, options, value, onChange, label }: SegmentedControlProps<V>) {
  return (
    <div id={id} role="radiogroup" aria-label={label} className="inline-flex rounded-lg bg-surface-muted p-1">
      {options.map((o) => (
        <button
          key={o.value}
          id={optionId(id, o)}
          type="button"
          role="radio"
          aria-checked={value === o.value}
          onClick={() => { onChange(o.value) }}
          className={cn('rounded-md px-3 py-1.5 text-sm font-medium transition-colors', value === o.value ? 'bg-surface text-fg shadow-card' : 'text-fg-muted hover:text-fg')}
        >
          {o.label}
        </button>
      ))}
    </div>
  )
}
