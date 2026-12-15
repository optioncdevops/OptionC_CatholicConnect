import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface FieldActionButtonProps {
  /** Stable id of the button. */
  id: string
  /** Accessible name, Title Case ("Copy Link"). */
  label: string
  /** The icon before the text. */
  icon: ReactNode
  /** The visible text (`Copy`, `Copied`); omit for an icon-only button. */
  children?: ReactNode
  onClick: () => void
  disabled?: boolean
}

/**
 * A button joined to the right edge of a text box (the `actionButton` of `InputField`): the input squares off its right corners and this button squares off its left ones, so the two read as one control. It is as tall as the field, takes the
 * field's own border (the shared edge is drawn once), a subtle theme-tinted fill, a deeper tint on hover and the focus ring on top. Use it for an action on the value of that field (Copy); for a + that adds an option to a list use `QuickAddButton`.
 */
export function FieldActionButton({ id, label, icon, children, onClick, disabled }: FieldActionButtonProps) {
  return (
    <button
      id={id}
      type="button"
      aria-label={label}
      disabled={disabled}
      onClick={onClick}
      className={cn(
        '-ml-px inline-flex min-h-10 shrink-0 items-center justify-center gap-2 self-stretch rounded-r-lg border border-field-border bg-primary-50 px-3.5 text-base font-semibold text-primary-700 transition-colors',
        'hover:border-primary-300 hover:bg-primary-100 focus-visible:z-10 focus-visible:ring-2 focus-visible:ring-ring/80 focus-visible:outline-none disabled:pointer-events-none disabled:opacity-50',
        'dark:bg-primary-500/10 dark:text-primary-300 dark:hover:bg-primary-500/20',
      )}
    >
      <span className="flex items-center text-lg" aria-hidden>{icon}</span>
      {children ? <span>{children}</span> : null}
    </button>
  )
}
