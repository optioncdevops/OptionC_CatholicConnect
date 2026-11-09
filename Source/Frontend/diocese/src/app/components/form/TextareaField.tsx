import { useId, type Ref, type TextareaHTMLAttributes } from 'react'
import { cn } from '@app/utilities/cn'
import { describedBy, FieldShell, fieldBase, fieldBorder } from './FieldShell'

export interface TextareaFieldProps extends Omit<TextareaHTMLAttributes<HTMLTextAreaElement>, 'className'> {
  label?: string
  hint?: string
  error?: string
  /** Shows `n / maxLength` under the box (needs `value` and `maxLength`). */
  showCount?: boolean
  ref?: Ref<HTMLTextAreaElement>
}

export function TextareaField({ label, hint, error, showCount, id, required, rows = 4, ref, ...rest }: TextareaFieldProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const length = typeof rest.value === 'string' ? rest.value.length : 0
  return (
    <FieldShell id={fieldId} label={label} required={required} hint={hint} error={error}>
      <textarea
        ref={ref}
        id={fieldId}
        rows={rows}
        required={required}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(fieldId, error, hint)}
        className={cn(fieldBase, fieldBorder(error), 'resize-y py-2')}
        {...rest}
      />
      {showCount && rest.maxLength && <p className="text-right text-xs text-fg-subtle">{length} / {rest.maxLength}</p>}
    </FieldShell>
  )
}
