import { useId, type ReactNode } from 'react'
import { Loader2, Send } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { IconButton } from './IconButton'

export interface ComposeBoxProps {
  /** Id of the text box (`txtaAIChatMessage`); the error line gets `{id}-error`, the one the form focus helper looks for. */
  id?: string
  /** The accessible name of the text box (there is no visible label). */
  label: string
  value: string
  onValueChange: (value: string) => void
  onBlur?: () => void
  placeholder?: string
  /** The most characters the box takes (the person cannot type more). */
  maxLength?: number
  rows?: number
  disabled?: boolean
  /** The message under the box; the box turns red. */
  error?: string
  /** A short line under the box, at the start (a key hint). */
  hint?: string
  /** Show `n / maxLength` under the box, at the end (needs `maxLength`). */
  showCount?: boolean
  /** The controls at the bottom right of the box, before the submit button (a menu, a toggle). */
  actions?: ReactNode
  /** Id of the round submit button (`btnSendAIChat`). */
  submitId?: string
  /** The name and tooltip of the submit button; default `Send`. */
  submitLabel?: string
  /** The submit button shows its spinner and is off. */
  submitLoading?: boolean
  submitDisabled?: boolean
}

/**
 * A rounded message box: a large text area on top, and a bar at the bottom right with the `actions` and a round submit button (a paper plane). It sits in a form: the button submits it,
 * and the form decides what a Ctrl+Enter does. The box grows to a limit and then scrolls; the border takes the brand colour on focus and turns red on an error.
 */
export function ComposeBox({ id, label, value, onValueChange, onBlur, placeholder, maxLength, rows = 3, disabled, error, hint, showCount, actions, submitId, submitLabel = 'Send', submitLoading, submitDisabled }: ComposeBoxProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const errorId = `${fieldId}-error`
  const counted = showCount && maxLength !== undefined
  return (
    <div className="flex min-w-0 flex-col gap-1.5">
      <div
        className={cn(
          'flex flex-col rounded-2xl border bg-surface shadow-card transition-[border-color,box-shadow] dark:bg-surface-raised',
          error ? 'border-danger-500 focus-within:ring-2 focus-within:ring-danger-500/25' : 'border-field-border focus-within:border-primary-500 focus-within:ring-2 focus-within:ring-primary-500/35 dark:focus-within:ring-primary-400/50',
          disabled && 'bg-surface-muted opacity-70 shadow-none',
        )}
      >
        <textarea
          id={fieldId}
          aria-label={label}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? errorId : undefined}
          rows={rows}
          maxLength={maxLength}
          disabled={disabled}
          placeholder={placeholder}
          value={value}
          onChange={(event) => { onValueChange(event.target.value) }}
          onBlur={onBlur}
          className="block max-h-48 min-h-20 w-full resize-none bg-transparent px-4 pt-3 text-base text-fg placeholder:text-fg-subtle focus:outline-none disabled:cursor-not-allowed"
        />
        <div className="flex items-center justify-end gap-2 px-3 pt-1 pb-3">
          {actions}
          <IconButton
            id={submitId}
            type="submit"
            label={submitLabel}
            aria-busy={submitLoading || undefined}
            disabled={disabled || submitDisabled || submitLoading}
            icon={submitLoading ? <Loader2 className="size-4 animate-spin" aria-hidden /> : <Send className="size-4" aria-hidden />}
            className="rounded-full bg-primary-600 text-white shadow-card hover:bg-primary-700 hover:text-white active:bg-primary-800"
          />
        </div>
      </div>
      {hint || counted ? (
        <div className="flex items-center justify-between gap-3 px-1 text-xs text-fg-subtle">
          <span>{hint}</span>
          {counted ? <span className="tabular-nums">{value.length} / {maxLength}</span> : null}
        </div>
      ) : null}
      {error ? <p id={errorId} role="alert" className="text-sm text-danger-700 dark:text-danger-400">{error}</p> : null}
    </div>
  )
}
