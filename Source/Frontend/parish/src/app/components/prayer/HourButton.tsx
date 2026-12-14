export type HourState = 'open' | 'needs' | 'mine'

export interface HourButtonProps {
  id?: string
  /** The hour (`3:00 PM`). */
  label: string
  /** The line under it (`2 adorers`, `Your hour · 2 adorers`). */
  caption: string
  /** `mine` is filled, `needs` has a warning outline (fewer than two adorers), `open` is plain. */
  state?: HourState
  disabled?: boolean
  onClick: () => void
}

const STATE: Record<HourState, string> = {
  open: 'border-line bg-surface hover:border-primary-300 dark:bg-surface-raised',
  needs: 'border-warning-500 bg-surface dark:bg-surface-raised',
  mine: 'border-primary-600 bg-primary-600 text-white dark:border-primary-400 dark:bg-primary-400 dark:text-primary-950',
}

/** One hour of the adoration grid: a small bordered button with the hour and how many adorers have it. */
export function HourButton({ id, label, caption, state = 'open', disabled, onClick }: HourButtonProps) {
  return (
    <button id={id} type="button" disabled={disabled} aria-pressed={state === 'mine'} onClick={onClick} className={`grid gap-0.5 rounded-lg border px-2.5 py-2 text-left transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-not-allowed disabled:opacity-55 ${STATE[state]}`}>
      <b className="text-[0.9375rem]">{label}</b>
      <span className={state === 'mine' ? 'text-xs opacity-85' : 'text-xs text-fg-muted'}>{caption}</span>
    </button>
  )
}
