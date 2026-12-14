import { cn } from '@app/utilities/cn'

export interface VideoTileProps {
  id?: string
  title: string
  /** The line under the title (`Sacraments · Continue watching`). */
  caption: string
  /** The length (`6:12`), shown on the picture. */
  duration?: string
  /** How much was watched, 0 to 100; a thin bar under the picture. */
  progress?: number
  /** A colour for the picture; the tile picks one by index when none is given. */
  tint?: number
  /** The poster of the video; when it is empty or cannot load, the coloured picture shows. */
  thumbnailUrl?: string
  onClick: () => void
}

const TINTS: readonly string[] = ['bg-primary-200', 'bg-[#f1deb0]', 'bg-[#cfe8d6]', 'bg-[#cfdef3]']

/** One video of the Faith Formation Videos grid: a coloured 16:9 picture with a play disc and the length, a progress strip, a title and a caption; the whole tile is the button. */
export function VideoTile({ id, title, caption, duration, progress, tint = 0, thumbnailUrl, onClick }: VideoTileProps) {
  return (
    <button id={id} type="button" onClick={onClick} className="flex flex-col overflow-hidden rounded-xl border border-line bg-surface p-0 text-left hover:border-primary-300 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring dark:bg-surface-raised dark:hover:border-primary-600">
      <span className={cn('relative grid aspect-video w-full place-items-center', TINTS[tint % TINTS.length])}>
        {thumbnailUrl ? <img src={thumbnailUrl} alt="" loading="lazy" referrerPolicy="no-referrer" className="absolute inset-0 size-full object-cover" /> : null}
        <span className="relative grid size-10 place-items-center rounded-full bg-white/90 text-primary-700" aria-hidden>
          <svg viewBox="0 0 24 24" className="ml-0.5 size-4" fill="currentColor"><path d="M7 4l13 8-13 8z" /></svg>
        </span>
        {duration ? <span className="absolute right-2 bottom-2 rounded bg-black/55 px-1.5 py-px text-xs font-bold text-white">{duration}</span> : null}
      </span>
      {progress ? (
        <span className="block h-1 w-full bg-surface-muted"><i className="block h-full bg-primary-600 dark:bg-primary-400" style={{ width: `${Math.min(100, progress)}%` }} /></span>
      ) : null}
      <span className="grid gap-0.5 px-3 pt-2.5 pb-3">
        <b className="text-[0.9375rem] leading-snug text-fg">{title}</b>
        <span className="text-[0.8125rem] text-fg-muted">{caption}</span>
      </span>
    </button>
  )
}
