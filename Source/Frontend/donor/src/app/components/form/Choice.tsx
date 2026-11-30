import { useId, type InputHTMLAttributes, type ReactNode, type Ref } from 'react'
import { cn } from '@app/utilities/cn'
import { displayFieldError } from '@app/utilities/formErrors'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Tooltip } from '@app/components/ui/Tooltip'
import { FieldShell } from './FieldShell'
import type { Option } from './NativeSelect'

export interface CheckboxProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'className' | 'type'> {
  label: ReactNode
  description?: string
  error?: string
  ref?: Ref<HTMLInputElement>
}

export function Checkbox({ label, description, error, id, ref, ...rest }: CheckboxProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  return (
    <div className="flex flex-col gap-1">
      <label htmlFor={fieldId} className="flex cursor-pointer items-start gap-2.5 has-disabled:cursor-not-allowed has-disabled:opacity-60">
        <input ref={ref} id={fieldId} type="checkbox" aria-invalid={error ? true : undefined} className="mt-0.5 size-4 shrink-0 cursor-pointer rounded border-field-border accent-primary-600 dark:accent-primary-400" {...rest} />
        <span className="text-sm text-fg">
          {label}
          {description && <span className="block text-xs text-fg-muted">{description}</span>}
        </span>
      </label>
      {error && <p role="alert" className="text-xs text-danger-700 dark:text-danger-400">{displayFieldError(error)}</p>}
    </div>
  )
}

/** The id of one option of a group: the option's own id, else the group id followed by the option value (`rdoGender` + `Male`). */
const optionId = (groupId: string | undefined, option: Option): string | undefined => option.id ?? (groupId ? `${groupId}${toPascalCase(option.value)}` : undefined)

interface GroupShellProps {
  /** Id of the group (`rdoGender`); each option's control gets this id plus its value. */
  id?: string
  legend?: string
  hint?: string
  error?: string
  required?: boolean
  inline?: boolean
  children: ReactNode
}

function GroupShell({ id, legend, hint, error, required, inline, children }: GroupShellProps) {
  return (
    // Shaped like FieldShell (Donor, 2026-11-25): the same 6 px gaps and a message line kept free under the options, so a radio or checkbox
    // group lines up with the text fields and selects beside it in a FilterBar or FormGrid (they are aligned on their bottom edge).
    <fieldset id={id} className="flex min-w-0 flex-col gap-1.5">
      {legend && <legend className="mb-1.5 text-[15px] font-medium text-fg">{legend}{required && <span className="ml-0.5 text-danger-600 dark:text-danger-400" aria-hidden>*</span>}</legend>}
      <div className={cn('flex gap-x-6 gap-y-2', inline ? 'min-h-9 flex-row flex-wrap items-center' : 'flex-col')}>{children}</div>
      <div className="min-h-5">
        {error ? <p role="alert" className="text-sm text-danger-700 dark:text-danger-400">{displayFieldError(error)}</p> : hint && <p className="text-sm text-fg-muted">{hint}</p>}
      </div>
    </fieldset>
  )
}

export interface CheckboxGroupProps extends Omit<GroupShellProps, 'children'> {
  options: Option[]
  value: string[]
  onChange: (value: string[]) => void
}

export function CheckboxGroup({ options, value, onChange, ...shell }: CheckboxGroupProps) {
  return (
    <GroupShell {...shell}>
      {options.map((o) => (
        <Checkbox key={o.value} id={optionId(shell.id, o)} label={o.label} description={o.description} disabled={o.disabled} checked={value.includes(o.value)} onChange={(e) => { onChange(e.target.checked ? [...value, o.value] : value.filter((v) => v !== o.value)) }} />
      ))}
    </GroupShell>
  )
}

export interface RadioGroupProps extends Omit<GroupShellProps, 'children'> {
  name: string
  options: Option[]
  value: string | null | undefined
  onChange: (value: string) => void
}

export function RadioGroup({ name, options, value, onChange, ...shell }: RadioGroupProps) {
  return (
    <GroupShell {...shell}>
      {options.map((o) => (
        <label key={o.value} className="flex cursor-pointer items-start gap-2.5 has-disabled:cursor-not-allowed has-disabled:opacity-60">
          <input id={optionId(shell.id, o)} type="radio" name={name} value={o.value} aria-label={o.label} disabled={o.disabled} checked={value === o.value} onChange={() => { onChange(o.value) }} className="mt-0.5 size-4 shrink-0 cursor-pointer border-field-border accent-primary-600 dark:accent-primary-400" />
          <span className="text-sm text-fg">
            {o.label}
            {o.description && <span className="block text-xs text-fg-muted">{o.description}</span>}
          </span>
        </label>
      ))}
    </GroupShell>
  )
}

export interface RadioButtonProps {
  /** Id of the radio input (`rdoPrimaryPaymentMethod12`). */
  id?: string
  /** The radio group: every row's radio with the same name is one group, so only one is checked. */
  name: string
  /** Accessible name, shown as a tooltip on hover or focus (no visible text). */
  label: string
  checked: boolean
  onChange: () => void
  disabled?: boolean
}

/**
 * A radio without visible text, sized like a small `IconButton` (28 px) so it lines up with the icon buttons of a table's actions column; its
 * name is the tooltip and the accessible label. For a choice of one row among many (the Primary row of a list), where a `RadioGroup` with its
 * legend and message line would make the row taller. Donor only (accepted F-15 deviation, 2026-11-30).
 */
export function RadioButton({ id, name, label, checked, onChange, disabled }: RadioButtonProps) {
  return (
    <Tooltip text={label}>
      <label className="inline-flex size-7 shrink-0 cursor-pointer items-center justify-center rounded-lg transition-colors hover:bg-surface-muted has-disabled:cursor-not-allowed has-disabled:opacity-60 has-focus-visible:ring-2 has-focus-visible:ring-ring/80">
        <input id={id} type="radio" name={name} aria-label={label} checked={checked} disabled={disabled} onChange={onChange} className="size-4 cursor-pointer border-field-border accent-primary-600 focus-visible:outline-none dark:accent-primary-400" />
      </label>
    </Tooltip>
  )
}

export interface SwitchProps {
  label: string
  description?: string
  checked: boolean
  onChange: (checked: boolean) => void
  disabled?: boolean
  id?: string
  /**
   * Draw it as a form field (Donor, 2026-11-25): the label on top as on every field, the toggle in a 36 px row where an input box would be,
   * and the message line reserved, so a switch lines up with the text fields and dates beside it in a `FormGrid`. Off: the settings-list
   * look (label at the start, toggle at the end of the row).
   */
  field?: boolean
}

/** On / off toggle (a `role="switch"` button). */
export function Switch({ label, description, checked, onChange, disabled, id, field }: SwitchProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  if (field) {
    return (
      <FieldShell id={fieldId} label={label}>
        <div className="flex h-9 items-center gap-3">
          <button
            id={fieldId}
            type="button"
            role="switch"
            aria-checked={checked}
            disabled={disabled}
            onClick={() => { onChange(!checked) }}
            className={cn('relative inline-flex h-6 w-11 shrink-0 items-center rounded-full transition-colors disabled:opacity-50', checked ? 'bg-primary-600 dark:bg-primary-400' : 'bg-field-border')}
          >
            <span className={cn('inline-block size-5 rounded-full bg-white shadow transition-transform', checked ? 'translate-x-5.5' : 'translate-x-0.5')} />
          </button>
          {description && <span className="text-sm text-fg-muted">{description}</span>}
        </div>
      </FieldShell>
    )
  }
  return (
    <div className="flex items-start justify-between gap-4">
      <label htmlFor={fieldId} className="cursor-pointer text-sm text-fg">
        {label}
        {description && <span className="block text-xs text-fg-muted">{description}</span>}
      </label>
      <button
        id={fieldId}
        type="button"
        role="switch"
        aria-checked={checked}
        disabled={disabled}
        onClick={() => { onChange(!checked) }}
        className={cn('relative inline-flex h-6 w-11 shrink-0 items-center rounded-full transition-colors disabled:opacity-50', checked ? 'bg-primary-600 dark:bg-primary-400' : 'bg-field-border')}
      >
        <span className={cn('inline-block size-5 rounded-full bg-white shadow transition-transform', checked ? 'translate-x-5.5' : 'translate-x-0.5')} />
      </button>
    </div>
  )
}

export interface SegmentedControlProps<V extends string> {
  /** Id of the group (`filterStatus`); each button gets this id plus its value. */
  id?: string
  options: Option<V>[]
  value: V
  onChange: (value: V) => void
  label?: string
}

/** A short either-or choice shown as joined buttons (a filter, a view switch). */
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
