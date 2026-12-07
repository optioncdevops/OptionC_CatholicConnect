import { Controller, type Control, type FieldPath, type FieldValues } from 'react-hook-form'
import { CircleCheck, ImageOff } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { useFormReadOnly } from './FormReadOnly'

/** One choice of an `ImageChoiceGroup`: `value` is what the form keeps, `label` the caption, `image` the picture shown (a placeholder when there is none). */
export interface ImageChoiceOption {
  value: string
  label: string
  description?: string
  image?: string
  disabled?: boolean
}

export interface ImageChoiceGroupProps {
  /** The id of the group; each choice is `{id}{value}` (rule F-20). */
  id: string
  /** The name of the group, read by a screen reader. */
  legend: string
  options: readonly ImageChoiceOption[]
  value: string
  onChange: (value: string) => void
  disabled?: boolean
  error?: string
}

/**
 * A single choice shown as picture cards: the person clicks a card (or moves with the arrow keys) instead of a radio button. Each card is a real radio input,
 * hidden but focusable, so the keyboard and a screen reader work as in a radio group. The chosen card has a coloured frame and a check mark.
 */
export function ImageChoiceGroup({ id, legend, options, value, onChange, disabled, error }: ImageChoiceGroupProps) {
  return (
    <fieldset id={id} className="flex min-w-0 flex-col gap-1.5" aria-invalid={Boolean(error)}>
      <legend className="sr-only">{legend}</legend>
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {options.map((option) => {
          const checked = option.value === value
          const locked = disabled === true || option.disabled === true
          const inputId = `${id}${option.value}`
          return (
            <label key={option.value} htmlFor={inputId}
              className={cn('relative flex flex-col overflow-hidden rounded-xl border-2 bg-surface transition-[border-color,box-shadow]',
                'has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-ring/80 has-[:focus-visible]:ring-offset-2 has-[:focus-visible]:ring-offset-page',
                checked ? 'border-primary-500 shadow-card' : 'border-line',
                locked ? 'cursor-default' : 'cursor-pointer hover:border-primary-400',
                locked && !checked && 'opacity-60',
                error && !checked && 'border-danger-500')}>
              <input id={inputId} type="radio" name={id} value={option.value} checked={checked} disabled={locked} className="sr-only" onChange={() => { onChange(option.value) }} />
              <span className="flex aspect-square items-center justify-center overflow-hidden bg-surface-muted">
                {option.image ? <img src={option.image} alt="" className="size-full object-contain" /> : <ImageOff className="size-8 text-fg-subtle" aria-hidden="true" />}
              </span>
              <span className={cn('flex flex-col gap-0.5 border-t px-3 py-2', checked ? 'border-primary-500 bg-primary-50 dark:bg-primary-950' : 'border-line')}>
                <span className="flex items-center gap-2">
                  <span className={cn('min-w-0 flex-1 truncate text-sm font-semibold', checked ? 'text-primary-700 dark:text-primary-300' : 'text-fg')}>{option.label}</span>
                  {checked ? <CircleCheck className="size-4 shrink-0 text-primary-600 dark:text-primary-300" aria-hidden="true" /> : null}
                </span>
                {option.description ? <span className="text-xs text-fg-muted">{option.description}</span> : null}
              </span>
            </label>
          )
        })}
      </div>
      {error ? <p className="text-xs text-danger-500" role="alert" aria-live="polite">{error}</p> : null}
    </fieldset>
  )
}

/** `ImageChoiceGroup` bound to react-hook-form: the field keeps the `value` of the chosen card; a view-only `Form` locks every card. */
export function FormImageChoiceGroup<T extends FieldValues>({ control, name, id, legend, options, disabled }: { control: Control<T>; name: FieldPath<T>; id: string; legend: string; options: readonly ImageChoiceOption[]; disabled?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <ImageChoiceGroup id={id} legend={legend} options={options} disabled={disabled || readOnly} value={(field.value as string | undefined) ?? ''} onChange={(next) => { field.onChange(next) }} error={fieldState.error?.message} />
    )} />
  )
}
