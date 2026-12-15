import { useRef, type ClipboardEvent, type KeyboardEvent } from 'react'
import { Controller, type Control, type FieldPath, type FieldValues } from 'react-hook-form'
import { cn } from '@app/utilities/cn'
import { RequiredReporter } from './FormProgress'
import { useFormReadOnly } from './FormReadOnly'
import { FieldShell, describedBy, fieldBase, fieldBorder } from './FieldShell'

const NOT_DIGIT = /\D/g

export interface OtpInputProps {
  /** The stable id (rule F-20): the first box has it, the others `{id}-2`, `{id}-3` ... */
  id: string
  label?: string
  /** The number of boxes (one digit each). */
  length: number
  /** The digits typed so far (at most `length`). */
  value: string
  onChange: (value: string) => void
  onBlur?: () => void
  required?: boolean
  disabled?: boolean
  autoFocus?: boolean
  hint?: string
  error?: string
}

/**
 * A one-time code as one box per digit. Typing a digit moves to the next box, Backspace clears and moves back, the arrow keys move, and pasting (or the phone's
 * code suggestion on the first box) fills every box at once. Only digits are kept; the value is the digits in order.
 */
export function OtpInput({ id, label, length, value, onChange, onBlur, required, disabled, autoFocus, hint, error }: OtpInputProps) {
  const boxes = useRef<(HTMLInputElement | null)[]>([])
  const digits = Array.from({ length }, (_, index) => value[index] ?? '')
  const focusBox = (index: number) => { boxes.current[Math.max(0, Math.min(length - 1, index))]?.focus() }

  const setFrom = (index: number, typed: string) => {
    const clean = typed.replace(NOT_DIGIT, '')
    if (clean === '') return
    const next = (value.slice(0, index) + clean).slice(0, length)
    onChange(next)
    focusBox(next.length)
  }

  const handleKeyDown = (index: number, e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Backspace') {
      e.preventDefault()
      const at = digits[index] === '' ? index - 1 : index
      if (at < 0) return
      onChange(value.slice(0, at))
      focusBox(at)
    } else if (e.key === 'ArrowLeft') {
      e.preventDefault()
      focusBox(index - 1)
    } else if (e.key === 'ArrowRight') {
      e.preventDefault()
      focusBox(index + 1)
    }
  }

  const handlePaste = (index: number, e: ClipboardEvent<HTMLInputElement>) => {
    e.preventDefault()
    setFrom(index, e.clipboardData.getData('text'))
  }

  return (
    <FieldShell id={id} label={label} required={required} hint={hint} error={error}>
      <div role="group" aria-label={label} className="flex gap-2">
        {digits.map((digit, index) => (
          <input
            key={index}
            ref={(element) => { boxes.current[index] = element }}
            id={index === 0 ? id : `${id}-${String(index + 1)}`}
            type="text"
            inputMode="numeric"
            autoComplete={index === 0 ? 'one-time-code' : 'off'}
            maxLength={index === 0 ? length : 1}
            aria-label={`${label ?? 'Code'} Digit ${String(index + 1)}`}
            aria-invalid={error ? true : undefined}
            aria-describedby={describedBy(id, error, hint)}
            aria-required={required}
            disabled={disabled}
            autoFocus={autoFocus && index === 0}
            value={digit}
            onChange={(e) => { setFrom(index, e.target.value) }}
            onKeyDown={(e) => { handleKeyDown(index, e) }}
            onPaste={(e) => { handlePaste(index, e) }}
            onFocus={(e) => { e.target.select() }}
            onBlur={onBlur}
            className={cn(fieldBase, fieldBorder(error), 'h-12 w-11 px-0 text-center text-lg font-semibold tabular-nums')}
          />
        ))}
      </div>
    </FieldShell>
  )
}

export interface FormOtpFieldProps<T extends FieldValues> extends Omit<OtpInputProps, 'value' | 'onChange' | 'onBlur' | 'error'> {
  control: Control<T>
  name: FieldPath<T>
}

/** The react-hook-form binding of `OtpInput`: the form keeps the digits as one string; the error, blur and view-only mode of the surrounding `Form` are wired. */
export function FormOtpField<T extends FieldValues>({ control, name, disabled, ...rest }: FormOtpFieldProps<T>) {
  const readOnly = useFormReadOnly()
  return (
    <>
      <RequiredReporter control={control} name={name} required={rest.required} />
      <Controller control={control} name={name} render={({ field, fieldState }) => (
        <OtpInput {...rest} disabled={Boolean(disabled) || readOnly} value={(field.value as string | undefined) ?? ''} onChange={field.onChange} onBlur={field.onBlur} error={fieldState.error?.message} />
      )} />
    </>
  )
}
