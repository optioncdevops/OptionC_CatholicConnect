import { useId, type InputHTMLAttributes, type ReactNode, type Ref } from 'react'
import { Info } from '@app/components/icons/fontAwesome'
import { INFO_TIP_CLASS, Tooltip } from '@app/components/ui/Tooltip'
import { cn } from '@app/utilities/cn'
import { displayFieldError } from '@app/utilities/formErrors'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { Option } from './NativeSelect'

export interface CheckboxProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'className' | 'type'> {
  label: ReactNode
  /** Shown as an "i" info icon after the label (a tooltip), not as text under it. */
  description?: string
  error?: string
  ref?: Ref<HTMLInputElement>
}

export function Checkbox({ label, description, error, id, ref, ...rest }: CheckboxProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  return (
    <div className="flex flex-col gap-1">
      <div className="flex items-center gap-1.5">
        <label htmlFor={fieldId} className="flex cursor-pointer items-start gap-2.5 has-disabled:cursor-not-allowed has-disabled:opacity-60">
          <input ref={ref} id={fieldId} type="checkbox" aria-invalid={error ? true : undefined} className="mt-0.5 size-4 shrink-0 cursor-pointer rounded border-field-border accent-primary-600 dark:accent-primary-400" {...rest} />
          <span className="text-sm text-fg">{label}</span>
        </label>
        {description && (
          <Tooltip text={description} side="top" bubbleClassName={INFO_TIP_CLASS}>
            <button type="button" aria-label={`About ${typeof label === 'string' ? label : 'this option'}`} className="flex size-4 items-center justify-center rounded-full text-sm text-primary-600 transition hover:bg-primary-50 dark:text-primary-400 hover:text-primary-700 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none dark:hover:bg-primary-950 dark:hover:text-primary-300">
              <Info className="info-icon" aria-hidden />
            </button>
          </Tooltip>
        )}
      </div>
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
  /** No minimum height: the group is as tall as its options, for a group inside a table cell. */
  dense?: boolean
  children: ReactNode
}

function GroupShell({ id, legend, hint, error, required, inline, dense, children }: GroupShellProps) {
  return (
    <fieldset id={id} className={cn('flex min-w-0 flex-col', dense ? 'gap-0' : 'gap-2')}>
      {legend && <legend className="mb-1.5 text-sm font-medium text-fg">{legend}{required && <span className="ml-0.5 text-danger-600 dark:text-danger-400" aria-hidden>*</span>}</legend>}
      <div className={cn('flex gap-x-6 gap-y-2', inline ? cn('flex-row flex-wrap items-center', !dense && 'min-h-9') : 'flex-col', dense && 'gap-y-0')}>{children}</div>
      {error ? <p role="alert" className="text-xs text-danger-700 dark:text-danger-400">{displayFieldError(error)}</p> : hint && <p className="text-xs text-fg-muted">{hint}</p>}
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

export interface SwitchProps {
  label: string
  description?: string
  checked: boolean
  onChange: (checked: boolean) => void
  disabled?: boolean
  id?: string
}

/** On / off toggle (a `role="switch"` button). */
export function Switch({ label, description, checked, onChange, disabled, id }: SwitchProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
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
        className={cn('relative inline-flex h-5 w-9 shrink-0 cursor-pointer items-center rounded-full transition-colors before:absolute before:-inset-1.5 before:content-[""] focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:ring-offset-2 focus-visible:ring-offset-surface focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50 motion-reduce:transition-none', checked ? 'bg-primary-600 hover:bg-primary-700 dark:bg-primary-400 dark:hover:bg-primary-300' : 'bg-field-border hover:bg-line-strong')}
      >
        <span className={cn('inline-block size-4 rounded-full bg-white shadow-sm transition-transform motion-reduce:transition-none', checked ? 'translate-x-[1.125rem]' : 'translate-x-0.5')} />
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
