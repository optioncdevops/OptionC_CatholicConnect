import type { ReactNode } from 'react'
import { CircleAlert, Info } from '@app/components/icons/fontAwesome'
import { useFilterBarTight } from '@app/components/layout/filterBarFit'
import { INFO_TIP_CLASS, Tooltip } from '@app/components/tooltips/Tooltip'
import { cn } from '@app/utilities/cn'

/** Classes every text-like control shares, so inputs, selects and pickers look alike. The text is 16 px so a phone browser does not zoom in on focus. */
export const fieldBase =
  'block w-full rounded-lg border bg-field px-3 text-base text-fg shadow-card placeholder:text-fg-subtle transition-[border-color,box-shadow,background-color] focus:border-primary-500 focus:ring-2 focus:ring-primary-500/35 dark:focus:ring-primary-400/50 focus:outline-none disabled:cursor-not-allowed disabled:bg-surface-muted disabled:text-fg-subtle disabled:opacity-60 disabled:shadow-none in-data-[readonly=true]:disabled:cursor-default in-data-[readonly=true]:disabled:text-fg in-data-[readonly=true]:disabled:opacity-100 read-only:cursor-default read-only:bg-surface-muted/60 read-only:shadow-none read-only:hover:border-field-border read-only:focus:border-field-border read-only:focus:ring-0'
/** Border of a field (`field-border` is 3:1 on the field in light and dark): a validation error also tints the surface (Unified Directory look), so a wrong field is visible beside the message. */
export const fieldBorder = (error?: string) => (error ? 'border-danger-500 bg-danger-50/40 focus:border-danger-500 focus:ring-danger-500/25 dark:bg-danger-700/10' : 'border-field-border hover:border-primary-500')
/** Height and text size of a single-line field: 36 px in the app, 48 px (`lg`) where a bigger target helps, as on the sign-in page. */
export const fieldHeight = (size: 'md' | 'lg' = 'md') => (size === 'lg' ? 'h-12 text-base' : 'h-10 text-base')
export const fieldMinHeight = 'min-h-10 text-base'

export interface FieldShellProps {
  id: string
  label?: string
  required?: boolean
  hint?: string
  error?: string
  /** Hide the label visually (still read by a screen reader), for a field inside a table cell. */
  hideLabel?: boolean
  /** Larger label, for a `lg` field. */
  large?: boolean
  /** A control on the same line as the hint or error, at the end (for example a "Forgot Password?" link). */
  action?: ReactNode
  /** Keep one line free under the field for its hint or error, so the fields below do not jump when a message appears or goes. On by default; off when the label is hidden (a field inside a table cell). */
  reserveMessage?: boolean
  className?: string
  children: ReactNode
}

/** Label, control slot, hint and error line of one form field. Every control renders inside it. */
export function FieldShell({ id, label, required, hint, error, hideLabel, large, action, reserveMessage, className, children }: FieldShellProps) {
  const tight = useFilterBarTight()
  const reserve = reserveMessage ?? !hideLabel
  // With a visible label the hint is an info icon with a tooltip beside the label (its text stays in the page for a screen reader); otherwise it is a line under the control.
  const tipHint = Boolean(hint && label && !hideLabel)
  const message = error ? (
    <p id={`${id}-error`} role="alert" className="flex items-start gap-1.5 text-sm text-danger-700 dark:text-danger-400">
      <CircleAlert className="mt-0.5 size-4 shrink-0" aria-hidden />
      <span>{error}</span>
    </p>
  ) : hint && !tipHint ? (
    <p id={`${id}-hint`} className="text-sm text-fg-muted">{hint}</p>
  ) : null
  return (
    <div className={cn('flex min-w-0 flex-col gap-1.5', className)}>
      {label && (
        <div className={cn('flex items-center gap-1', large ? 'text-base' : 'text-sm')}>
          <label htmlFor={id} className={cn(large ? 'text-base' : 'text-sm', 'font-medium text-fg', hideLabel && 'sr-only')}>
            {label}
            {required && (
              <>
                <span className="ml-0.5 text-danger-700 in-data-[readonly=true]:hidden dark:text-danger-400" aria-hidden>*</span>
                <span className="sr-only in-data-[readonly=true]:hidden"> (required)</span>
              </>
            )}
          </label>
          {tipHint && hint && (
            <>
              <Tooltip content={hint} side="top" className={INFO_TIP_CLASS}>
                <button type="button" aria-label={`About ${label}`} className="relative flex size-5 after:absolute after:-inset-0.5 after:content-[''] items-center justify-center rounded-full text-primary-600 transition hover:bg-primary-100 dark:text-primary-400 hover:text-primary-700 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none dark:hover:bg-primary-950 dark:hover:text-primary-300">
                  <Info className="info-icon" aria-hidden />
                </button>
              </Tooltip>
              <span id={`${id}-hint`} className="sr-only">{hint}</span>
            </>
          )}
        </div>
      )}
      {children}
      {(message || action || reserve) && (
        <div className={cn('flex items-start justify-between gap-3', reserve && (tight ? 'min-h-2' : 'min-h-5'))}>
          <div className="min-w-0 flex-1">{message}</div>
          {action}
        </div>
      )}
    </div>
  )
}

/** The `aria-describedby` value that points at the hint or error line of a field. */
export const describedBy = (id: string, error?: string, hint?: string) => (error ? `${id}-error` : hint ? `${id}-hint` : undefined)
