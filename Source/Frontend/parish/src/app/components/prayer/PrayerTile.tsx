import type { ReactNode } from 'react'

export interface PrayerTileProps {
  /** Id of the tile (`tileRosary`). */
  id?: string
  /** The round icon at the top. */
  icon: ReactNode
  /** The small line under the icon (`Today's rosary`). */
  label: string
  /** The bold line (`Tuesday · Sorrowful Mysteries`). */
  title: string
  /** Progress from 0 to 100, drawn as a thin bar (a novena). */
  progress?: number
  onClick: () => void
}

/** One shortcut tile of the Today tab: a round icon, a label, a bold line and an optional progress bar; the whole tile is the button and lifts on hover. */
export function PrayerTile({ id, icon, label, title, progress, onClick }: PrayerTileProps) {
  return (
    <button id={id} type="button" onClick={onClick} className="flex flex-col gap-1.5 rounded-xl border border-line bg-surface p-4 text-left transition duration-150 hover:-translate-y-0.5 hover:border-primary-300 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring motion-reduce:transition-none motion-reduce:hover:translate-y-0 dark:bg-surface-raised dark:hover:border-primary-600">
      <span className="grid size-[2.625rem] place-items-center rounded-full bg-primary-50 text-primary-700 dark:bg-primary-500/15 dark:text-primary-300 [&>svg]:size-5" aria-hidden>{icon}</span>
      <span className="text-sm text-fg-muted">{label}</span>
      <b className="text-base leading-snug text-fg">{title}</b>
      {progress !== undefined ? (
        <span className="h-2 overflow-hidden rounded-full bg-surface-muted" role="progressbar" aria-valuenow={Math.round(progress)} aria-valuemin={0} aria-valuemax={100} aria-label={label}>
          <i className="block h-full rounded-full bg-primary-600 dark:bg-primary-400" style={{ width: `${Math.min(100, Math.max(0, progress))}%` }} />
        </span>
      ) : null}
    </button>
  )
}
