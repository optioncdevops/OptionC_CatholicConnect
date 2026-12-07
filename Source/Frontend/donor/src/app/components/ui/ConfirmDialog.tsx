import { useCallback, useId, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { CircleAlert, CircleCheck, Trash2, TriangleAlert } from '@app/components/icons/fontAwesome'
import { useDialogFocus } from '@app/hooks/useDialogFocus'
import { cn } from '@app/utilities/cn'
import { Button } from './Button'

export interface ConfirmDialogProps {
  /** Id of the dialog (`dlgDeleteUser`); its buttons get `{id}Cancel` and `{id}Confirm`. */
  id?: string
  open: boolean
  /** The short action title ("Delete Event", "Deactivate User"). */
  title: string
  /** The question in sentence case ("Are you sure to delete this Event?"), with any consequence after it ("This cannot be undone."). */
  message: ReactNode
  /** The record the answer applies to ("Christmas Celebration 2026", a file name), shown in bold under the message; left out or empty, no line is shown. */
  recordName?: ReactNode
  /** The action of the confirm button ("Delete"): its visible caption with `answers="labels"`, else the second part of its accessible name ("Yes, delete"). */
  confirmLabel?: string
  /** The safe answer ("Cancel", "Keep Editing"): its visible caption with `answers="labels"`, else the second part of its accessible name. */
  cancelLabel?: string
  /**
   * `yes-no` (the default, owner standard 2026-12-04): the buttons read No and Yes. `labels`: they read `cancelLabel` and `confirmLabel`, for a question whose
   * answers are not a plain yes or no (leave a form with unsaved changes: Keep Editing / Discard).
   */
  answers?: 'yes-no' | 'labels'
  /**
   * The kind of action, which picks the icon and the colour of the Yes button: `primary` a plain question or a step forward (approve, publish, sync), `success`
   * an activation, `warning` a step back that can be undone (deactivate, discard changes), `danger` a deletion or removal.
   */
  tone?: 'primary' | 'success' | 'warning' | 'danger'
  /** The icon of the action when the default of the tone does not fit (danger: a trash can, success: a check, warning: a triangle, primary: an info sign). */
  confirmIcon?: ReactNode
  loading?: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** The soft disc behind the action icon, by tone (theme tokens: the same in every app, each with its own brand colour). */
const CHIP = {
  primary: 'bg-primary-600/10 text-primary-700 ring-primary-600/10 dark:bg-primary-400/15 dark:text-primary-300 dark:ring-primary-400/10',
  success: 'bg-success-600/10 text-success-700 ring-success-600/10 dark:bg-success-400/15 dark:text-success-400 dark:ring-success-400/10',
  warning: 'bg-warning-600/15 text-warning-700 ring-warning-600/10 dark:bg-warning-400/15 dark:text-warning-400 dark:ring-warning-400/10',
  danger: 'bg-danger-600/10 text-danger-700 ring-danger-600/10 dark:bg-danger-400/15 dark:text-danger-400 dark:ring-danger-400/10',
} as const

/** The action icon of each tone. */
const GLYPH = { primary: CircleAlert, success: CircleCheck, warning: TriangleAlert, danger: Trash2 } as const

/** Whether a record name has something to show (not empty, not only spaces). */
const hasText = (value: ReactNode): boolean => (typeof value === 'string' ? value.trim() !== '' : value !== null && value !== undefined && value !== false)

/**
 * A compact confirmation (owner standard 2026-12-04): unlike a form dialog it has no header or footer band. A centred card shows the action icon on a soft disc of its
 * tone, the short title, the question in sentence case, the record it applies to in bold, and two equal buttons, No on the left and Yes on the right
 * (Yes in the colour of the action: red for a deletion, amber for a step back, green for an activation, the brand colour otherwise).
 *
 * The dialog behaviour is the one of `Modal`: portal, `role="alertdialog"` with its title and message as name and description, focus trap and focus return
 * (`useDialogFocus`). Focus starts on No, so Enter right after opening never confirms. A press on the backdrop or Escape does not close it but makes the card swell
 * briefly (the `Modal` rule of 2026-11-16); only No or Yes answers. While `loading`, Yes shows its spinner and No is disabled, so the action cannot run twice.
 */
export function ConfirmDialog({ id, open, title, message, recordName, confirmLabel = 'Confirm', cancelLabel = 'Cancel', answers = 'yes-no', tone = 'primary', confirmIcon, loading, onConfirm, onCancel }: ConfirmDialogProps) {
  const titleId = useId()
  const messageId = useId()
  const panelRef = useRef<HTMLDivElement>(null)
  const safeRef = useRef<HTMLDivElement>(null)

  /** The highlight of a press outside the card or of Escape: a ring and, unless the person asked for less motion, a small swell (as `Modal`). */
  const highlight = useCallback(() => {
    const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    const ring = (width: number) => `0 0 0 ${String(width)}px color-mix(in srgb, var(--ring) 55%, transparent)`
    panelRef.current?.animate(
      [
        { boxShadow: ring(0), transform: 'scale(1)' },
        { boxShadow: ring(5), transform: calm ? 'scale(1)' : 'scale(1.02)', offset: 0.35 },
        { boxShadow: ring(0), transform: 'scale(1)' },
      ],
      { duration: 380, easing: 'cubic-bezier(0.2, 0, 0, 1)' },
    )
  }, [])

  useDialogFocus(open, panelRef, { initialRef: safeRef, onEscape: highlight })

  if (!open) return null
  const Glyph = GLYPH[tone]
  const yesNo = answers === 'yes-no'
  const showRecord = hasText(recordName)
  /** The accessible name of a Yes / No button: the answer and the action ("Yes, delete"), or the answer alone when the caller already said Yes / No. */
  const answerName = (answer: 'Yes' | 'No', action: string) => (!yesNo || action.toLowerCase() === answer.toLowerCase() ? undefined : `${answer}, ${action.toLowerCase()}`)

  return createPortal(
    <div className="fixed inset-0 z-50 flex items-center justify-center overflow-y-auto p-4">
      <div className="absolute inset-0 animate-fade-in bg-black/50 backdrop-blur-sm" onClick={highlight} aria-hidden />
      <div
        ref={panelRef}
        id={id}
        role="alertdialog"
        aria-modal="true"
        aria-labelledby={titleId}
        aria-describedby={messageId}
        tabIndex={-1}
        className="relative my-auto w-full max-w-sm animate-pop-in rounded-2xl border border-line bg-surface-raised p-6 text-center shadow-pop outline-none"
      >
        <span className={cn('mx-auto flex size-12 items-center justify-center rounded-full text-xl ring-8 [&_svg]:size-5', CHIP[tone])} aria-hidden>{confirmIcon ?? <Glyph className="size-5" />}</span>
        <h2 id={titleId} className="mt-4 font-sans text-lg leading-6 font-semibold tracking-tight text-fg [overflow-wrap:anywhere]">{title}</h2>
        <div id={messageId} className="mt-2 text-sm leading-5 text-fg-muted [overflow-wrap:anywhere]">
          <div>{message}</div>
          {showRecord && <p className="mt-1.5 font-semibold text-fg">{recordName}</p>}
        </div>
        <div className="mt-6 grid grid-cols-2 gap-3">
          <div ref={safeRef} className="contents">
            <Button
              id={id ? `${id}Cancel` : undefined}
              variant="outline"
              fullWidth
              aria-label={answerName('No', cancelLabel)}
              onClick={onCancel}
              disabled={loading}
              className="border-line text-fg hover:border-line-strong hover:bg-surface-muted dark:border-line dark:text-fg dark:hover:bg-surface-muted"
            >
              {yesNo ? 'No' : cancelLabel}
            </Button>
          </div>
          <Button
            id={id ? `${id}Confirm` : undefined}
            variant={tone}
            fullWidth
            aria-label={answerName('Yes', confirmLabel)}
            onClick={onConfirm}
            loading={loading}
          >
            {yesNo ? 'Yes' : confirmLabel}
          </Button>
        </div>
      </div>
    </div>,
    document.body,
  )
}
