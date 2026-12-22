export interface VideoThumbProps {
  id?: string
  /** The accessible name of the button (`Play Waiting is not empty time`). */
  label: string
  /** The poster of the video; when it is empty or cannot load, the soft violet picture shows. */
  thumbnailUrl?: string
  /** The length (`11:42`), shown at the bottom right of the picture. */
  duration?: string
  disabled?: boolean
  onClick: () => void
}

/** The small 16:9 picture at the start of a video row: the poster of the video, a round play button in the middle and the length at the bottom right; the whole picture is the button that plays the video. */
export function VideoThumb({ id, label, thumbnailUrl, duration, disabled, onClick }: VideoThumbProps) {
  return (
    <button id={id} type="button" aria-label={label} title={label} disabled={disabled} onClick={onClick} className="relative grid aspect-video w-44 shrink-0 place-items-center overflow-hidden rounded-lg bg-primary-100 p-0 hover:ring-2 hover:ring-primary-300 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-not-allowed disabled:opacity-60 dark:bg-primary-950">
      {thumbnailUrl ? <img src={thumbnailUrl} alt="" loading="lazy" referrerPolicy="no-referrer" className="absolute inset-0 size-full object-cover" /> : null}
      <span className="relative grid size-10 place-items-center rounded-full bg-white/90 text-primary-700" aria-hidden>
        <svg viewBox="0 0 24 24" className="ml-0.5 size-4" fill="currentColor"><path d="M7 4l13 8-13 8z" /></svg>
      </span>
      {duration ? <span className="absolute right-1.5 bottom-1.5 rounded bg-black/55 px-1.5 py-px text-xs font-bold text-white">{duration}</span> : null}
    </button>
  )
}
