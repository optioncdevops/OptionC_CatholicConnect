import { READ_ONLY_PLACEHOLDER, useFormReadOnly } from './FormReadOnly'
import { InputField } from './InputField'

/** The two address lines a form keeps in separate fields. */
export interface AddressLines {
  line1: string
  line2: string
}

export interface AddressLinesFieldProps {
  /** Base id of the pair: the boxes are `{id}Line1` and `{id}Line2` (`txtaAddress` gives `txtaAddressLine1`). */
  id?: string
  /** The name of the address ("Address", "Mailing Address"); each box is labelled "{label} Line 1" and "{label} Line 2". */
  label: string
  /** Line 1 is the required one. */
  required?: boolean
  disabled?: boolean
  autoFocus?: boolean
  /** The longest text of one line. */
  maxLength: number
  value: AddressLines
  onChange: (lines: AddressLines) => void
  onBlur?: () => void
  /** The error of each line, shown under its own box. */
  errors?: Partial<AddressLines>
}

/**
 * Address Line 1 and Address Line 2 as two single-line text boxes side by side on one row (one under the other on a phone). The form keeps two separate values, so the
 * API and its validators see line 1 and line 2 exactly as before. In a `FormGrid` the pair takes the full width.
 */
export function AddressLinesField({ id, label, required, disabled, autoFocus, maxLength, value, onChange, onBlur, errors }: AddressLinesFieldProps) {
  const readOnly = useFormReadOnly()
  const locked = disabled || readOnly
  return (
    <div className="col-span-full grid grid-cols-1 gap-4 md:grid-cols-2">
      <InputField
        id={id ? `${id}Line1` : undefined}
        name={id ? `${id}Line1` : 'addressLine1'}
        label={`${label} Line 1`}
        required={required}
        disabled={locked}
        autoFocus={autoFocus}
        placeholder={readOnly ? READ_ONLY_PLACEHOLDER : 'Enter address line 1'}
        maxLength={maxLength}
        value={value.line1}
        error={errors?.line1}
        onChange={(e) => { onChange({ ...value, line1: e.target.value }) }}
        onBlur={onBlur}
      />
      <InputField
        id={id ? `${id}Line2` : undefined}
        name={id ? `${id}Line2` : 'addressLine2'}
        label={`${label} Line 2`}
        disabled={locked}
        placeholder={readOnly ? READ_ONLY_PLACEHOLDER : 'Enter address line 2'}
        maxLength={maxLength}
        value={value.line2}
        error={errors?.line2}
        onChange={(e) => { onChange({ ...value, line2: e.target.value }) }}
        onBlur={onBlur}
      />
    </div>
  )
}
