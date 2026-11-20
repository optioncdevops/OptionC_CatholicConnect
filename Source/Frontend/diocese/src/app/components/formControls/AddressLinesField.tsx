import { useFormReadOnly } from './FormReadOnly'
import { TextareaField } from './TextareaField'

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

/** A line is one line of text: a pasted or typed new row becomes a space. */
const oneLine = (text: string): string => text.replace(/\s*[\r\n]+\s*/g, ' ')

/**
 * Address Line 1 and Address Line 2 as two small text areas side by side on one row (one under the other on a phone). The form keeps two separate values, so the
 * API and its validators see line 1 and line 2 exactly as before. In a `FormGrid` the pair takes the full width.
 */
export function AddressLinesField({ id, label, required, disabled, autoFocus, maxLength, value, onChange, onBlur, errors }: AddressLinesFieldProps) {
  const readOnly = useFormReadOnly()
  const locked = disabled || readOnly
  return (
    <div className="col-span-full grid grid-cols-1 gap-4 md:grid-cols-2">
      <TextareaField
        name={id ? `${id}Line1` : undefined}
        label={`${label} Line 1`}
        required={required}
        disabled={locked}
        autoFocus={autoFocus}
        placeholder="Enter address line 1"
        rows={2}
        showCharCount={false}
        maxLength={maxLength}
        value={value.line1}
        error={errors?.line1}
        onChange={(e) => { onChange({ ...value, line1: oneLine(e.target.value) }) }}
        onBlur={onBlur}
      />
      <TextareaField
        name={id ? `${id}Line2` : undefined}
        label={`${label} Line 2`}
        disabled={locked}
        placeholder="Enter address line 2"
        rows={2}
        showCharCount={false}
        maxLength={maxLength}
        value={value.line2}
        error={errors?.line2}
        onChange={(e) => { onChange({ ...value, line2: oneLine(e.target.value) }) }}
        onBlur={onBlur}
      />
    </div>
  )
}
