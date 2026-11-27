import { useState, type ReactNode } from 'react'
import { isNumericInputFormat } from '@app/utilities/inputFormat'
import { PHONE_MASK_LENGTH, formatPhoneMask, toPhoneDigits } from '@app/utilities/phoneFormat'
import { numberToText, toNumberOrUndefined } from '@app/utilities/valueConvert'
import { Controller, useController, type Control, type FieldPath, type FieldValues } from 'react-hook-form'
import { CheckboxGroup, Checkbox, RadioGroup, Switch, type CheckboxGroupProps, type CheckboxProps, type RadioGroupProps, type SwitchProps } from './Choice'
import { AddressLinesField, type AddressLinesFieldProps } from './AddressLinesField'
import { DateRangeField, type DateRange, type DateRangeFieldProps } from './DateRangeField'
import { FileUpload, type FileUploadProps } from './FileUpload'
import { MultiSelect, Select, type MultiSelectProps, type SelectProps } from './Select'
import { TagInput, type TagInputProps } from './TagInput'
import { TextField, type TextFieldProps } from './TextField'
import { TextareaField, type TextareaFieldProps } from './TextareaField'
import { NativeSelect, type NativeSelectProps } from './NativeSelect'
import { useFormReadOnly } from './FormReadOnly'
import { RichTextEditor, type RichTextEditorProps } from './RichTextEditor'

/**
 * react-hook-form bindings. Each one takes `control` and `name` and wires value, change, blur and the error message, so a form
 * lists its fields without any glue. Native controls (`TextField`, `TextareaField`, `NativeSelect`) also work with `register()`.
 */
interface Bind<T extends FieldValues> {
  control: Control<T>
  name: FieldPath<T>
}

/** The controls without a `disabled` prop of their own (tags, files, date range) are locked by a disabled `fieldset` that adds no box of its own. */
function Lockable({ locked, children }: { locked: boolean; children: ReactNode }) {
  return locked ? <fieldset disabled className="contents">{children}</fieldset> : <>{children}</>
}

/** The same for a group's options: every option is disabled. */
const lockOptions = <O extends { disabled?: boolean }>(options: O[], locked: boolean): O[] => (locked ? options.map((o) => ({ ...o, disabled: true })) : options)

/**
 * A text field that keeps a number: it shows the typed text while that text still means the stored number (so `12.` stays on screen while an
 * amount is typed) and the stored number otherwise (a reset, a loaded record).
 */
function NumberTextField({ value, onValueChange, ...rest }: Omit<TextFieldProps, 'value' | 'onChange'> & { value: number | undefined; onValueChange: (value: number | undefined) => void }) {
  const [text, setText] = useState(() => numberToText(value))
  const shown = toNumberOrUndefined(text) === value ? text : numberToText(value)
  return <TextField {...rest} value={shown} onChange={(e) => { setText(e.target.value); onValueChange(toNumberOrUndefined(e.target.value)) }} />
}

/** A `type="number"` field or an `integer` / `money` format stores a number (or `undefined` when empty) in the form; every other field stores the string. */
export function FormTextField<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<TextFieldProps, 'name' | 'value' | 'onChange' | 'onBlur' | 'error'>) {
  const readOnly = useFormReadOnly()
  if (isNumericInputFormat(rest.inputFormat)) {
    return (
      <Controller control={control} name={name} render={({ field, fieldState }) => (
        <NumberTextField
          {...rest}
          disabled={rest.disabled || readOnly}
          name={field.name}
          ref={field.ref}
          value={field.value as number | undefined}
          onValueChange={field.onChange}
          onBlur={field.onBlur}
          error={fieldState.error?.message}
        />
      )} />
    )
  }
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <TextField
        {...rest}
        disabled={rest.disabled || readOnly}
        name={field.name}
        ref={field.ref}
        value={(field.value as string | number | undefined) ?? ''}
        onChange={(e) => { field.onChange(rest.type === 'number' ? toNumberOrUndefined(e.target.value) : e.target.value) }}
        onBlur={field.onBlur}
        error={fieldState.error?.message}
      />
    )} />
  )
}

/** A US phone number: the field shows the mask `(###) ###-####` while the person types, the form stores only the digits (at most 10). */
export function FormPhoneField<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<TextFieldProps, 'name' | 'value' | 'onChange' | 'onBlur' | 'error' | 'type' | 'maxLength' | 'inputMode'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <TextField
        {...rest}
        disabled={rest.disabled || readOnly}
        type="tel"
        inputMode="numeric"
        maxLength={PHONE_MASK_LENGTH}
        name={field.name}
        ref={field.ref}
        value={formatPhoneMask(field.value as string | undefined)}
        onChange={(e) => { field.onChange(toPhoneDigits(e.target.value)) }}
        onBlur={field.onBlur}
        error={fieldState.error?.message}
      />
    )} />
  )
}

export function FormTextarea<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<TextareaFieldProps, 'name' | 'value' | 'onChange' | 'onBlur' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <TextareaField {...rest} disabled={rest.disabled || readOnly} name={field.name} ref={field.ref} value={(field.value as string | undefined) ?? ''} onChange={field.onChange} onBlur={field.onBlur} error={fieldState.error?.message} />
    )} />
  )
}

/** The rich-text field (P67): the form keeps the HTML ('' when the editor holds no text). */
export function FormRichTextEditor<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<RichTextEditorProps, 'value' | 'onChange' | 'onBlur' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <RichTextEditor {...rest} disabled={rest.disabled || readOnly} value={(field.value as string | undefined) ?? ''} onChange={field.onChange} onBlur={field.onBlur} error={fieldState.error?.message} />
    )} />
  )
}

export function FormNativeSelect<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<NativeSelectProps, 'name' | 'value' | 'onChange' | 'onBlur' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <NativeSelect {...rest} disabled={rest.disabled || readOnly} name={field.name} ref={field.ref} value={(field.value as string | undefined) ?? ''} onChange={field.onChange} onBlur={field.onBlur} error={fieldState.error?.message} />
    )} />
  )
}

export function FormSelect<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<SelectProps, 'value' | 'onChange' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Select {...rest} disabled={rest.disabled || readOnly} value={field.value as string | null} onChange={field.onChange} error={fieldState.error?.message} />
    )} />
  )
}

export function FormMultiSelect<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<MultiSelectProps, 'value' | 'onChange' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <MultiSelect {...rest} disabled={rest.disabled || readOnly} value={(field.value as string[] | undefined) ?? []} onChange={field.onChange} error={fieldState.error?.message} />
    )} />
  )
}

export function FormCheckbox<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<CheckboxProps, 'name' | 'checked' | 'onChange' | 'onBlur' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Checkbox {...rest} disabled={rest.disabled || readOnly} name={field.name} ref={field.ref} checked={Boolean(field.value)} onChange={(e) => { field.onChange(e.target.checked) }} onBlur={field.onBlur} error={fieldState.error?.message} />
    )} />
  )
}

export function FormCheckboxGroup<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<CheckboxGroupProps, 'value' | 'onChange' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (

    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <CheckboxGroup {...rest} options={lockOptions(rest.options, readOnly)} value={(field.value as string[] | undefined) ?? []} onChange={field.onChange} error={fieldState.error?.message} />
    )} />
  )
}

export function FormRadioGroup<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<RadioGroupProps, 'name' | 'value' | 'onChange' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (

    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <RadioGroup {...rest} options={lockOptions(rest.options, readOnly)} name={field.name} value={field.value as string | null} onChange={field.onChange} error={fieldState.error?.message} />
    )} />
  )
}

export function FormSwitch<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<SwitchProps, 'checked' | 'onChange'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field }) => <Switch {...rest} disabled={rest.disabled || readOnly} checked={Boolean(field.value)} onChange={field.onChange} />} />
  )
}

export function FormTagInput<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<TagInputProps, 'value' | 'onChange' | 'error'> & { disabled?: boolean }) {
  const { disabled, ...props } = rest
  const readOnly = useFormReadOnly()
  const locked = Boolean(disabled) || readOnly
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Lockable locked={locked}><TagInput {...props} value={(field.value as string[] | undefined) ?? []} onChange={field.onChange} error={fieldState.error?.message} /></Lockable>
    )} />
  )
}

export function FormFileUpload<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<FileUploadProps, 'value' | 'onChange' | 'error'> & { disabled?: boolean }) {
  const { disabled, ...props } = rest
  const readOnly = useFormReadOnly()
  const locked = Boolean(disabled) || readOnly
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Lockable locked={locked}><FileUpload {...props} value={(field.value as File[] | undefined) ?? []} onChange={field.onChange} error={fieldState.error?.message} /></Lockable>
    )} />
  )
}

export function FormDateRange<T extends FieldValues>({ control, name, ...rest }: Bind<T> & Omit<DateRangeFieldProps, 'value' | 'onChange' | 'error'> & { disabled?: boolean }) {
  const { disabled, ...props } = rest
  const readOnly = useFormReadOnly()
  const locked = Boolean(disabled) || readOnly
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Lockable locked={locked}><DateRangeField {...props} value={(field.value as DateRange | undefined) ?? { from: '', to: '' }} onChange={field.onChange} error={fieldState.error?.message} /></Lockable>
    )} />
  )
}

/** Two address fields (`name1`, `name2`) as two text areas side by side on one row, each with its own error. */
export function FormAddressLines<T extends FieldValues>({ control, name1, name2, ...rest }: { control: Control<T>; name1: FieldPath<T>; name2: FieldPath<T> } & Omit<AddressLinesFieldProps, 'value' | 'onChange' | 'onBlur' | 'errors'>) {
  const first = useController({ control, name: name1 })
  const second = useController({ control, name: name2 })
  const readOnly = useFormReadOnly()
  return (
    <AddressLinesField
      {...rest}
      disabled={rest.disabled || readOnly}
      value={{ line1: (first.field.value as string | undefined) ?? '', line2: (second.field.value as string | undefined) ?? '' }}
      onChange={(lines) => { first.field.onChange(lines.line1); second.field.onChange(lines.line2) }}
      onBlur={() => { first.field.onBlur(); second.field.onBlur() }}
      errors={{ line1: first.fieldState.error?.message, line2: second.fieldState.error?.message }}
    />
  )
}
