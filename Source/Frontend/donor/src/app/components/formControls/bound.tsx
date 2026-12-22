import { useState, type CSSProperties, type ReactNode } from 'react'
import { fitWidth, useFilterBarFit } from '@app/components/layout/filterBarFit'
import { RequiredReporter } from './FormProgress'
import { Controller, useController, type Control, type FieldError, type FieldPath, type FieldValues } from 'react-hook-form'
import { Search } from '@app/components/icons/fontAwesome'
import { ComposeBox, type ComposeBoxProps } from '@app/components/ui/ComposeBox'
import { numberToText, toNumberOrUndefined } from '@app/utilities/valueConvert'
import { PHONE_MASK_LENGTH, formatPhoneMask, toPhoneDigits } from '@app/utilities/phoneFormat'
import { AddressLinesField, type AddressLinesFieldProps } from './AddressLinesField'
import { CheckboxGroup } from './CheckboxGroup'
import { CommonCheckbox } from './CommonCheckbox'
import { CommonSwitch } from './CommonSwitch'
import { DateRangeField, type DateRange, type DateRangeFieldProps } from './DateRangeField'
import { Dropdown, type DropdownOptionGroup, type DropdownOptions } from './Dropdown'
import { READ_ONLY_PLACEHOLDER, useFormReadOnly } from './FormReadOnly'
import { InputField, type InputFieldProps } from './InputField'
import { MultiSelect } from './MultiSelect'
import { DatePicker } from './pickers/DatePicker'
import { DateTimePicker } from './pickers/DateTimePicker'
import { TimePicker } from './pickers/TimePicker'
import { RadioGroup } from './RadioGroup'
import { RichTextEditor } from './RichTextEditor'
import { TagInput, type TagInputProps } from './TagInput'
import { TextareaField } from './TextareaField'
import { FileDropzone, type FileDropzoneProps } from './FileDropzone'
import { inputModeOf, isNumericInputFormat, type InputFormat } from '@app/utilities/inputFormat'
import { displayFieldError } from '@app/utilities/formErrors'
import { normalizeRichText } from '@app/utilities/richText'
import type { InputValidationRule } from '@app/utilities/inputValidation'

/**
 * react-hook-form bindings over the form controls. Each one takes `control` and `name` and wires value, change, blur, the error message and the view-only mode of the
 * surrounding `Form`, so a page lists its fields without glue. `id` is the stable id of the control (rule F-20); `hint` is the text of the info icon beside the label.
 */
interface Bind<T extends FieldValues> {
  control: Control<T>
  name: FieldPath<T>
}

/** An option as a page writes it (`value` is what the form keeps, `label` what the person reads). */
export interface FieldOption {
  value: string
  label: string
  disabled?: boolean
  description?: string
  /** The heading the option is listed under (Donor: the family / friends groups); options of one group are kept together in their order. */
  group?: string
}

/** An option as the helpers of the pages write it. `id` is the id of its own control in a group; without it the group id plus the value is used. */
export interface Option<V extends string = string> extends FieldOption {
  value: V
  id?: string
}

/** One option as the form controls take it: `id` is what the form keeps, `value` what the person reads. */
const toControlOption = (option: FieldOption) => ({ id: option.value, value: option.label, disabled: option.disabled, description: option.description })

/** The options as a flat list (radio and checkbox groups, multi-select); a `group` is ignored. */
export const toFlatOptions = (options: readonly FieldOption[]) => options.map(toControlOption)

/**
 * The options of a dropdown. When any option names a `group`, the list is grouped (one heading per run of options with the same group, in their order; an option
 * without one goes under an empty heading); otherwise it is the flat list.
 */
export const toDropdownOptions = (options: readonly FieldOption[]): DropdownOptions => {
  if (!options.some((option) => option.group)) return toFlatOptions(options)
  const groups: DropdownOptionGroup[] = []
  for (const option of options) {
    const heading = option.group ?? ''
    const last = groups.at(-1)
    if (last && last.label === heading) last.options.push(toControlOption(option))
    else groups.push({ label: heading, options: [toControlOption(option)] })
  }
  return groups
}

/**
 * A field of an `integer` or `money` format (Donor): the person types text, the form keeps a number (or `undefined` when empty). The typed text is kept while it
 * still means the stored number, so "12." stays on screen while the decimals are typed.
 */
function NumberInputField({ value, onValueChange, ...rest }: Omit<InputFieldProps, 'value' | 'onChange'> & { value: number | undefined; onValueChange: (value: number | undefined) => void }) {
  const [text, setText] = useState(() => numberToText(value))
  const shown = toNumberOrUndefined(text) === value ? text : numberToText(value)
  return <InputField {...rest} value={shown} onChange={(e) => { setText(e.target.value); onValueChange(toNumberOrUndefined(e.target.value)) }} />
}

/** The controls without a `disabled` prop of their own are locked by a disabled `fieldset` that adds no box of its own. */
function Lockable({ locked, children }: { locked: boolean; children: ReactNode }) {
  return locked ? <fieldset disabled className="contents">{children}</fieldset> : <>{children}</>
}

const INPUT_RULES: Record<InputFormat, InputValidationRule> = { phone: 'phone', zip: 'zip', digits: 'digitsOnly', integer: 'digitsOnly', money: 'decimalOnly' }

/** The icon a field type shows at its start when the page gives none: only a search box has one. Email, phone, link and number fields carry no icon (the date and time pickers draw their own calendar and clock), so form controls look alike. */
const TYPE_ICON: Partial<Record<string, ReactNode>> = {
  search: <Search className="size-4" />,
}

//#region Text
export type FormTextFieldProps<T extends FieldValues> = Bind<T> & Omit<InputFieldProps, 'control' | 'name' | 'value' | 'onChange' | 'onBlur' | 'error' | 'label' | 'helperText' | 'size'> & {
  label: string
  /** The text of the info icon beside the label. */
  hint?: string
  /** `lg` is the taller field of a sign-in page. */
  size?: 'md' | 'lg'
  /** Restricts and shapes what is typed or pasted: `phone` is `(999) 999-9999`, `zip` is `12345` or `12345-6789`, `digits` keeps digits only. */
  inputFormat?: InputFormat
  /** A control at the end of the label line (a "Forgot Password?" link). */
  action?: ReactNode
  /** A short text at the start of the field instead of the icon: a currency symbol. */
  startSymbol?: string
  /** A short text at the end of the field: a unit or a percent sign. */
  endSymbol?: string
  min?: string | number
  max?: string | number
  /** A date field (`type="date"`) without its clear button; true by default. */
  clearable?: boolean
}

/**
 * A text field. `type="date"` is the calendar picker (US order, the form keeps `yyyy-MM-dd`), `type="time"` the time picker (`HH:mm`), `type="datetime-local"` the date and
 * time picker (the form keeps `yyyy-MM-ddTHH:mm`), `type="number"` stores a number
 * (or `undefined` when empty); every other type is the single-line input with the type's icon.
 */
export function FormTextField<T extends FieldValues>({ control, name, id, label, hint, size = 'md', inputFormat, type = 'text', min, max, action, startSymbol, endSymbol, startIcon, endIcon, className, clearable = true, ...rest }: FormTextFieldProps<T>) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={rest.required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => {
      const fieldId = id ?? field.name
      const error = displayFieldError(fieldState.error?.message)
      const disabled = Boolean(rest.disabled) || readOnly
      if (type === 'date') {
        return (
          <DatePicker name={fieldId} label={label} required={rest.required} placeholder={readOnly ? READ_ONLY_PLACEHOLDER : rest.placeholder} infoTooltip={hint} disabled={disabled} clearable={clearable} format="MM/dd/yyyy" outputFormat="yyyy-MM-dd"
            minDate={typeof min === 'string' ? min : undefined} maxDate={typeof max === 'string' ? max : undefined} value={(field.value as string | undefined) ?? ''} onChange={(value) => { field.onChange(value) }} error={error} />
        )
      }
      if (type === 'time') {
        return (
          <TimePicker name={fieldId} label={label} required={rest.required} placeholder={readOnly ? READ_ONLY_PLACEHOLDER : rest.placeholder} infoTooltip={hint} disabled={disabled} hideLabel={rest.hideLabel} value={(field.value as string | undefined) ?? ''} onChange={(value) => { field.onChange(value) }} error={error} />
        )
      }
      // A date and time is the app's own calendar with the hour and minute lists (the date and time pickers' look, not the browser's popup); the form keeps `yyyy-MM-ddTHH:mm`
      // as the native field did, an empty string when cleared, and `min` / `max` limit the days.
      if (type === 'datetime-local') {
        return (
          <DateTimePicker name={fieldId} label={label} required={rest.required} placeholder={readOnly ? READ_ONLY_PLACEHOLDER : rest.placeholder} infoTooltip={hint} disabled={disabled} displayFormat="MM/dd/yyyy hh:mm a" outputFormat="yyyy-MM-ddTHH:mm" showClearButton={clearable}
            minDate={typeof min === 'string' ? min.slice(0, 10) : undefined} maxDate={typeof max === 'string' ? max.slice(0, 10) : undefined} value={(field.value as string | undefined) ?? ''} onChange={(value) => { field.onChange(value ?? '') }} error={error} />
        )
      }
      const inputProps: InputFieldProps = {
        ...rest,
        name: fieldId,
        id: fieldId,
        type,
        label,
        infoTooltip: hint,
        labelAction: action,
        disabled,
        startIcon: startSymbol ? <span className="text-[15px] font-semibold">{startSymbol}</span> : startIcon === undefined ? TYPE_ICON[type] : startIcon,
        endIcon: endSymbol ? <span className="text-sm font-semibold">{endSymbol}</span> : endIcon,
        validationRule: inputFormat ? INPUT_RULES[inputFormat] : rest.validationRule,
        inputMode: inputFormat ? inputModeOf(inputFormat) : rest.inputMode,
        maxLength: inputFormat === 'phone' || inputFormat === 'zip' ? undefined : rest.maxLength,
        min,
        max,
        className: size === 'lg' ? `h-12 ${className ?? ''}` : className,
        onBlur: field.onBlur,
        error,
      }
      // Donor: an `integer` or `money` field keeps a number in the form (or `undefined` when empty), as the donor schemas expect.
      if (isNumericInputFormat(inputFormat)) return <NumberInputField {...inputProps} value={field.value as number | undefined} onValueChange={field.onChange} />
      return <InputField {...inputProps} value={(field.value as string | number | undefined) ?? ''} onChange={(e) => { field.onChange(type === 'number' ? toNumberOrUndefined(e.target.value) : e.target.value) }} />
    }} />
    </>
  )
}

/** A US phone number (Donor): the field shows the mask `(###) ###-####` while the person types, the form keeps only the digits (at most 10). */
export function FormPhoneField<T extends FieldValues>({ control, name, id, label, hint, required, disabled, placeholder, autoFocus, autoComplete }: Bind<T> & { id?: string; label: string; hint?: string; required?: boolean; disabled?: boolean; placeholder?: string; autoFocus?: boolean; /** The browser's autofill hint (`tel`). */ autoComplete?: string }) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <InputField
        name={id ?? field.name}
        id={id ?? field.name}
        type="tel"
        inputMode="numeric"
        label={label}
        infoTooltip={hint}
        required={required}
        autoFocus={autoFocus}
        autoComplete={autoComplete}
        placeholder={readOnly ? READ_ONLY_PLACEHOLDER : placeholder}
        disabled={Boolean(disabled) || readOnly}
        startIcon={TYPE_ICON.tel}
        maxLength={PHONE_MASK_LENGTH}
        value={formatPhoneMask(field.value as string | undefined)}
        onChange={(e) => { field.onChange(toPhoneDigits(e.target.value)) }}
        onBlur={field.onBlur}
        error={displayFieldError(fieldState.error?.message)}
      />
    )} />
    </>
  )
}

export function FormTextarea<T extends FieldValues>({ control, name, id, label, hint, rows = 4, maxLength, placeholder, required, disabled, autoFocus, showCount = false }: Bind<T> & {
  id?: string
  /** Donor: the box takes the focus when it appears (the first field of a dialog). */
  autoFocus?: boolean
  label: string
  hint?: string
  rows?: number
  maxLength?: number
  placeholder?: string
  required?: boolean
  disabled?: boolean
  /** Show `n / maxLength` under the box (needs `maxLength`). */
  showCount?: boolean
}) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <TextareaField name={id ?? field.name} label={label} infoTooltip={hint} rows={rows} maxLength={maxLength} placeholder={readOnly ? READ_ONLY_PLACEHOLDER : placeholder} required={required} disabled={disabled || readOnly} autoFocus={autoFocus}
        showCharCount={showCount} value={(field.value as string | undefined) ?? ''} onChange={(e) => { field.onChange(e.target.value) }} onBlur={field.onBlur} error={displayFieldError(fieldState.error?.message)} />
    )} />
    </>
  )
}

/** The compose box (a rounded message box with a bar for controls and a round submit button): the form keeps the text. `id` is the id of the text box. */
export function FormComposeBox<T extends FieldValues>({ control, name, disabled, ...box }: Bind<T> & Omit<ComposeBoxProps, 'value' | 'onValueChange' | 'onBlur' | 'error'>) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <ComposeBox {...box} disabled={disabled || readOnly} value={(field.value as string | undefined) ?? ''} onValueChange={field.onChange} onBlur={field.onBlur} error={fieldState.error?.message} />
    )} />
  )
}

/** The default text limit of every rich-text field (owner request 2026-12-17). */
const RICH_TEXT_MAX_LENGTH = 1000

/** The rich-text field: the form keeps the HTML ('' when the editor holds no text). At most `maxLength` characters of text (1,000 by default), counted at the top right. */
export function FormRichTextEditor<T extends FieldValues>({ control, name, id, label, hint, placeholder, minHeight, required, disabled, maxLength = RICH_TEXT_MAX_LENGTH }: Bind<T> & {
  id?: string
  label: string
  hint?: string
  placeholder?: string
  minHeight?: number | string
  required?: boolean
  disabled?: boolean
  /** The most characters of text (the tags not counted); 1,000 unless a page sets another. */
  maxLength?: number
  /** Accepted for the pages that ask for it; the editor takes focus when the person clicks into it. */
  autoFocus?: boolean
}) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <RichTextEditor id={id ?? field.name} label={label} infoTooltip={hint} placeholder={readOnly ? READ_ONLY_PLACEHOLDER : placeholder} minHeight={minHeight} required={required} disabled={disabled || readOnly} maxLength={maxLength}
        value={(field.value as string | undefined) ?? ''} onChange={(html) => { field.onChange(normalizeRichText(html)) }} error={displayFieldError(fieldState.error?.message)} />
    )} />
    </>
  )
}

/** Two address fields (`name1`, `name2`) as two text areas side by side on one row, each with its own error. */
export function FormAddressLines<T extends FieldValues>({ control, name1, name2, ...rest }: { control: Control<T>; name1: FieldPath<T>; name2: FieldPath<T> } & Omit<AddressLinesFieldProps, 'value' | 'onChange' | 'onBlur' | 'errors'>) {
  const first = useController({ control, name: name1 })
  const second = useController({ control, name: name2 })
  const readOnly = useFormReadOnly()
  return (
    <>
    <RequiredReporter control={control} name={name1} required={rest.required} />
    <AddressLinesField
      {...rest}
      disabled={rest.disabled || readOnly}
      value={{ line1: (first.field.value as string | undefined) ?? '', line2: (second.field.value as string | undefined) ?? '' }}
      onChange={(lines) => { first.field.onChange(lines.line1); second.field.onChange(lines.line2) }}
      onBlur={() => { first.field.onBlur(); second.field.onBlur() }}
      errors={{ line1: displayFieldError(first.fieldState.error?.message), line2: displayFieldError(second.fieldState.error?.message) }}
    />
    </>
  )
}
//#endregion

//#region Choices
export function FormSelect<T extends FieldValues>({ control, name, id, label, hint, options, placeholder, required, disabled, onSearch, searchable = true, clearable = true, hideLabel, compact, startIcon, autoFocus, actionButton }: Bind<T> & {
  id?: string
  label: string
  hint?: string
  options: readonly FieldOption[]
  placeholder?: string
  required?: boolean
  disabled?: boolean
  /** The search text changed: the options are the page's answer to it (a server-side list) and are not filtered here. */
  onSearch?: (text: string) => void
  /** The options are being fetched. */
  loading?: boolean
  searchable?: boolean
  clearable?: boolean
  /** Visually hide the label (it stays for a screen reader), for a select inside a table cell. */
  hideLabel?: boolean
  /** A 32 px select for a table row. */
  compact?: boolean
  /** An icon at the start of the field, before the selected text. */
  startIcon?: ReactNode
  /** The select takes the focus when the page opens (the first field of a form). */
  autoFocus?: boolean
  /** A control drawn right of the field, for example the + that opens a quick add (`QuickAddButton`); hidden while the form is read only. */
  actionButton?: ReactNode
}) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Dropdown actionButton={readOnly ? undefined : actionButton} name={id ?? field.name} label={label} infoTooltip={hint} options={toDropdownOptions(options)} placeholder={readOnly ? READ_ONLY_PLACEHOLDER : placeholder} required={required} disabled={disabled || readOnly} searchable={searchable} clearable={clearable}
        hideLabel={hideLabel} compact={compact} startIcon={startIcon} autoFocus={autoFocus} onSearchChange={onSearch} autoSelectSingleOption={false} value={(field.value as string | null | undefined) ?? ''} onValueChange={(value) => { field.onChange(value ?? '') }} error={displayFieldError(fieldState.error?.message)} />
    )} />
    </>
  )
}

export function FormMultiSelect<T extends FieldValues>({ control, name, id, label, hint, options, placeholder, required, disabled, loading, onSearch, scrollable, createdName, createLabel, createValidate, createMaxLength, createMatches, actionButton }: Bind<T> & {
  id?: string
  label: string
  hint?: string
  options: readonly FieldOption[]
  placeholder?: string
  required?: boolean
  disabled?: boolean
  /** The options are being fetched. */
  loading?: boolean
  /** The search text changed: the options are the page's answer to it (a server-side list) and are not filtered here. */
  onSearch?: (text: string) => void
  /** Cap the height of the selected chips, so a long selection scrolls inside the field. */
  scrollable?: boolean
  /** Creatable mode: the form field (a `string[]`) that keeps the texts the person typed and added, shown as chips after the chosen options; the field of `name` keeps the ids of the chosen options. Giving it turns the add button on (see `MultiSelect`). */
  createdName?: FieldPath<T>
  /** The noun in the add button: `Add "x" as new {createLabel}`. */
  createLabel?: string
  /** Refuses a text to add with an inline message (returns it), or accepts it (returns nothing). */
  createValidate?: (text: string) => string | undefined
  /** The longest text the person may type to add. */
  createMaxLength?: number
  /** Tells that a typed text is the same as an option besides the label comparison (for example the code inside a label). */
  createMatches?: (text: string, optionLabel: string) => boolean
  /** A control drawn right of the field, for example the + that opens a quick add (`QuickAddButton`); hidden while the form is read only. */
  actionButton?: ReactNode
}) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => {
      const select = (created?: { items: string[]; onChange: (items: string[]) => void; error?: string }) => (
        <MultiSelect actionButton={readOnly ? undefined : actionButton} name={id ?? field.name} label={label} infoTooltip={hint} options={toFlatOptions(options)} placeholder={readOnly ? READ_ONLY_PLACEHOLDER : placeholder} required={required} disabled={disabled || readOnly} loading={loading} onSearchChange={onSearch} scrollable={scrollable}
          creatable={created !== undefined} createLabel={createLabel} createValidate={createValidate} createMaxLength={createMaxLength} createMatches={createMatches} createdItems={created?.items} onCreatedItemsChange={created?.onChange}
          value={(field.value as string[] | undefined) ?? []} onValueChange={(value) => { field.onChange(value) }} error={displayFieldError(fieldState.error?.message ?? created?.error)} />
      )
      if (createdName === undefined) return select()
      return (
        <Controller control={control} name={createdName} render={({ field: createdField, fieldState: createdState }) => select({ items: (createdField.value as string[] | undefined) ?? [], onChange: (items) => { createdField.onChange(items) }, error: createdState.error?.message })} />
      )
    }} />
    </>
  )
}

export function FormCheckbox<T extends FieldValues>({ control, name, id, label, hint, disabled, required, fieldAligned }: Bind<T> & { id?: string; label: string; hint?: string; disabled?: boolean; required?: boolean; /** Lines the checkbox up with the text fields beside it in a form grid (an empty label row, then a row of the input height). */ fieldAligned?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <CommonCheckbox name={id ?? field.name} label={label} helperText={hint} required={required} disabled={disabled || readOnly} fieldAligned={fieldAligned} checked={Boolean(field.value)} onCheckedChange={(checked) => { field.onChange(checked) }} error={displayFieldError(fieldState.error?.message)} />
    )} />
    </>
  )
}

export function FormSwitch<T extends FieldValues>({ control, name, id, label, description, disabled, fieldAligned, hideLabel }: Bind<T> & { id?: string; label: string; description?: string; disabled?: boolean; /** Lines the switch up with the text fields beside it in a form grid (label on top, the switch centred in an input-height row). */ fieldAligned?: boolean; /** Visually hide the label (it stays for a screen reader), in a table cell under a column header. */ hideLabel?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field }) => (
      <CommonSwitch name={id ?? field.name} label={label} helperText={description} disabled={disabled || readOnly} checked={Boolean(field.value)} fieldAligned={fieldAligned} hideLabel={hideLabel} onCheckedChange={(checked) => { field.onChange(checked) }} />
    )} />
  )
}

export function FormCheckboxGroup<T extends FieldValues>({ control, name, id, legend, options, disabled, inline, required, hideLegend }: Bind<T> & { id?: string; legend: string; options: readonly FieldOption[]; disabled?: boolean; /** The options sit in one row. */ inline?: boolean; required?: boolean; /** Visually hide the legend (it stays for a screen reader), when a heading above already names the group. */ hideLegend?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <CheckboxGroup name={id ?? field.name} label={legend} hideLabel={hideLegend} options={toFlatOptions(options)} required={required} disabled={disabled || readOnly} direction={inline ? 'horizontal' : 'vertical'} value={(field.value as string[] | undefined) ?? []} onValueChange={(value) => { field.onChange(value) }} error={displayFieldError(fieldState.error?.message)} />
    )} />
  )
}

export function FormRadioGroup<T extends FieldValues>({ control, name, id, legend, options, disabled, inline, required, autoFocus, hideLegend }: Bind<T> & { id?: string; legend: string; options: readonly FieldOption[]; disabled?: boolean; /** The options sit in one row. */ inline?: boolean; required?: boolean; /** Focuses the group when the form is first shown (the first control of the form, F-21). */ autoFocus?: boolean; /** Visually hide the legend (it stays for a screen reader), when a heading above already names the group. */ hideLegend?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={required} />
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <RadioGroup name={id ?? field.name} autoFocus={autoFocus} label={legend} hideLabel={hideLegend} options={toFlatOptions(options)} required={required} disabled={disabled || readOnly} direction={inline ? 'horizontal' : 'vertical'} value={(field.value as string | undefined) ?? ''} onValueChange={(value) => { field.onChange(value) }} error={displayFieldError(fieldState.error?.message)} />
    )} />
    </>
  )
}
//#endregion

//#region Value-based
/** A single select outside a form (a filter bar, a toolbar): the same dropdown with a plain `value` and `onChange`; `null` is reported when it is cleared. */
export function Select({ id, label, hint, options, value, onChange, placeholder, required, disabled, clearable = true, searchable = true, error, hideLabel, onSearch, compact, autoFocus }: {
  id?: string
  label: string
  hint?: string
  /** A 32 px select for a table row. */
  compact?: boolean
  /** The select takes the focus when the page opens (the first field of a page). */
  autoFocus?: boolean
  options: readonly FieldOption[]
  value: string | null | undefined
  onChange: (value: string | null) => void
  placeholder?: string
  required?: boolean
  disabled?: boolean
  clearable?: boolean
  searchable?: boolean
  error?: string
  /** Visually hide the label (it stays for a screen reader), for a select inside a table cell. */
  hideLabel?: boolean
  /** The options are being fetched. */
  loading?: boolean
  onSearch?: (text: string) => void
}) {
  const fit = useFilterBarFit()
  const dropdown = (
    <Dropdown name={id} label={label} infoTooltip={hint} options={toDropdownOptions(options)} placeholder={placeholder} required={required} disabled={disabled} clearable={clearable} searchable={searchable} onSearchChange={onSearch}
      hideLabel={hideLabel} compact={compact} autoFocus={autoFocus} error={displayFieldError(error)} autoSelectSingleOption={false} value={value ?? ''} onValueChange={(next) => { onChange(next ? next : null) }} />
  )
  if (!fit) return dropdown
  // In a `FilterBar` with `fit` the select is as wide as its longest text (full width on a phone).
  const width = fitWidth([label, placeholder, ...options.map((option) => option.label)])
  return <div className="w-full sm:w-(--filter-fit-width)" style={{ '--filter-fit-width': width } as CSSProperties}>{dropdown}</div>
}

/**
 * A text field outside a form (a table row, a toolbar) with a plain `value` and `onChange` (Donor): `inputFormat` shapes what is typed (`money` digits and two
 * decimals), `startSymbol` shows a currency symbol, `hideLabel` keeps the label for a screen reader only.
 */
export function TextInput({ id, label, value, onChange, inputFormat, startSymbol, hideLabel, maxLength, placeholder, disabled, error }: {
  id: string
  label: string
  value: string
  onChange: (value: string) => void
  inputFormat?: InputFormat
  /** A short text at the start of the field: a currency symbol. */
  startSymbol?: string
  hideLabel?: boolean
  maxLength?: number
  placeholder?: string
  disabled?: boolean
  error?: string
}) {
  return (
    <InputField name={id} id={id} label={label} hideLabel={hideLabel} value={value} onChange={(e) => { onChange(e.target.value) }} placeholder={placeholder} disabled={disabled} error={displayFieldError(error)}
      maxLength={inputFormat === 'phone' || inputFormat === 'zip' ? undefined : maxLength} validationRule={inputFormat ? INPUT_RULES[inputFormat] : undefined}
      inputMode={inputFormat ? inputModeOf(inputFormat) : undefined} startIcon={startSymbol ? <span className="text-[15px] font-semibold">{startSymbol}</span> : undefined} />
  )
}

//#endregion

//#region Composites
/** The message of a tag list: the list's own rule, else the first rule of one tag (a rule on one tag sits on the item, `tags.0`, not on the list). */
const tagListError = (error: FieldError | undefined): string | undefined => {
  if (!error) return undefined
  if (error.message) return error.message
  for (const item of Object.values(error as unknown as Record<string, unknown>)) {
    if (typeof item === 'object' && item !== null && 'message' in item && typeof item.message === 'string') return item.message
  }
  return undefined
}

export function FormTagInput<T extends FieldValues>({ control, name, disabled, ...rest }: Bind<T> & Omit<TagInputProps, 'value' | 'onChange' | 'error'> & { disabled?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Lockable locked={Boolean(disabled) || readOnly}><TagInput {...rest} value={(field.value as string[] | undefined) ?? []} onChange={field.onChange} error={displayFieldError(tagListError(fieldState.error))} /></Lockable>
    )} />
  )
}

export function FormFileDropzone<T extends FieldValues>({ control, name, disabled, ...rest }: Bind<T> & Omit<FileDropzoneProps, 'value' | 'onChange' | 'error'> & { disabled?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Lockable locked={Boolean(disabled) || readOnly}><FileDropzone {...rest} value={(field.value as File[] | undefined) ?? []} onChange={field.onChange} error={displayFieldError(fieldState.error?.message)} /></Lockable>
    )} />
  )
}

export function FormDateRange<T extends FieldValues>({ control, name, disabled, ...rest }: Bind<T> & Omit<DateRangeFieldProps, 'value' | 'onChange' | 'error'> & { disabled?: boolean }) {
  const readOnly = useFormReadOnly()
  return (
    <Controller control={control} name={name} render={({ field, fieldState }) => (
      <Lockable locked={Boolean(disabled) || readOnly}><DateRangeField {...rest} value={(field.value as DateRange | undefined) ?? { from: '', to: '' }} onChange={field.onChange} error={displayFieldError(fieldState.error?.message)} /></Lockable>
    )} />
  )
}
//#endregion
