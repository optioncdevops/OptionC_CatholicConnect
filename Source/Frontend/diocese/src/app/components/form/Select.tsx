import { OptionPicker, type OptionPickerProps } from './OptionPicker'

type Shared = Omit<OptionPickerProps, 'selected' | 'multiple' | 'onChange'>

export interface SelectProps extends Shared {
  value: string | null | undefined
  onChange: (value: string | null) => void
}

/** Searchable single select. `value` is the option value or empty; the clear button reports `null`. */
export function Select({ value, onChange, ...rest }: SelectProps) {
  return <OptionPicker {...rest} multiple={false} selected={value ? [value] : []} onChange={(values) => { onChange(values[0] ?? null) }} />
}

export interface MultiSelectProps extends Shared {
  value: string[]
  onChange: (value: string[]) => void
}

/** Searchable multi select shown as removable chips. */
export function MultiSelect({ value, onChange, ...rest }: MultiSelectProps) {
  return <OptionPicker {...rest} multiple selected={value} onChange={onChange} />
}
