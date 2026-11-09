import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** Classes every text-like control shares, so inputs, selects and pickers look alike. */
export const fieldBase =
  'block w-full rounded-md border bg-surface px-3 text-sm text-fg shadow-xs placeholder:text-fg-subtle transition-colors focus:border-primary-500 focus:ring-2 focus:ring-primary-500/25 focus:outline-none disabled:cursor-not-allowed disabled:bg-surface-muted disabled:opacity-60'
export const fieldBorder = (error?: string) => (error ? 'border-danger-500 focus:border-danger-500 focus:ring-danger-500/25' : 'border-line-strong hover:border-primary-400')
export const fieldHeight = 'h-10'

export interface FieldShellProps {
  id: string
  label?: string
  required?: boolean
  hint?: string
  error?: string
  /** Hide the label visually (still read by a screen reader), for a field inside a table cell. */
  hideLabel?: boolean
  className?: string
  children: ReactNode
}

/** Label, control slot, hint and error line of one form field. Every control renders inside it. */
export function FieldShell({ id, label, required, hint, error, hideLabel, className, children }: FieldShellProps) {
  return (
    <div className={cn('flex min-w-0 flex-col gap-1.5', className)}>
      {label && (
        <label htmlFor={id} className={cn('text-sm font-medium text-fg', hideLabel && 'sr-only')}>
          {label}
          {required && <span className="ml-0.5 text-danger-600" aria-hidden>*</span>}
        </label>
      )}
      {children}
      {error ? (
        <p id={`${id}-error`} role="alert" className="text-xs text-danger-600">{error}</p>
      ) : (
        hint && <p id={`${id}-hint`} className="text-xs text-fg-muted">{hint}</p>
      )}
    </div>
  )
}

/** The `aria-describedby` value that points at the hint or error line of a field. */
export const describedBy = (id: string, error?: string, hint?: string) => (error ? `${id}-error` : hint ? `${id}-hint` : undefined)
