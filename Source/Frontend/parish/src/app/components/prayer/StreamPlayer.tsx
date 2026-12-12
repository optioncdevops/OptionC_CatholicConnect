import { useId, type ReactNode } from 'react'

export interface StreamPlayerProps {
  id?: string
  /** The tag at the top left (`UP NEXT`, `LIVE`, `ENDED`). */
  tag: string
  /** True shows a red dot in the tag. */
  live?: boolean
  title: string
  /** The line under the title (`Today · 12:10 PM CT · Fr. Joseph Miller`). */
  detail?: string
  /** The line at the bottom left. */
  note?: string
  /** The button at the bottom right. */
  action?: ReactNode
  /** The address of a video player to show instead of the picture (a YouTube embed); the title, the detail and the button then stand under it. */
  embedUrl?: string
}

/** A 16:9 light violet player panel with a church picture, a status tag, the title and the presider, and a note with one action; the livestream card of the Livestream & Videos tab. */
export function StreamPlayer({ id, tag, live, title, detail, note, action, embedUrl }: StreamPlayerProps) {
  const glowId = `streamGlow${useId().replace(/:/g, '')}`
  if (embedUrl) {
    return (
      <div id={id} className="mx-auto grid w-full max-w-xl gap-3">
        <iframe src={embedUrl} title={title} allow="accelerometer; autoplay; encrypted-media; picture-in-picture; fullscreen" allowFullScreen referrerPolicy="strict-origin-when-cross-origin" className="aspect-video w-full rounded-xl border border-line bg-surface-muted" />
        <div className="flex flex-wrap items-center justify-between gap-2.5 text-sm">
          <span>
            <b className="flex items-center gap-1.5 text-base text-fg"><i className={live ? 'size-2 rounded-full bg-[#ff5c7a]' : 'size-2 rounded-full bg-[#aaa]'} />{tag} · {title}</b>
            {detail ? <span className="text-fg-muted">{detail}</span> : null}
          </span>
          {action}
        </div>
      </div>
    )
  }
  return (
    <div id={id} className="relative mx-auto aspect-video w-full max-w-xl overflow-hidden rounded-xl bg-[linear-gradient(160deg,#efe9fb,#d3c5f1)] text-primary-900">
      <svg viewBox="0 0 640 360" preserveAspectRatio="xMidYMid slice" className="absolute inset-0 size-full" aria-hidden>
        <defs>
          <radialGradient id={glowId} cx=".5" cy=".3" r=".6">
            <stop offset="0" stopColor="#ffd56b" stopOpacity=".35" />
            <stop offset="1" stopColor="#ffd56b" stopOpacity="0" />
          </radialGradient>
        </defs>
        <rect width="640" height="360" fill={`url(#${glowId})`} />
        <path d="M220 360V170l100-70 100 70v190" fill="#a58bd9" opacity=".55" />
        <path d="M290 360v-90a30 30 0 0 1 60 0v90" fill="#7d5fc0" opacity=".7" />
        <path d="M320 40v60M300 62h40" stroke="#d4a017" strokeWidth="7" strokeLinecap="round" />
        <rect x="200" y="300" width="240" height="18" rx="3" fill="#f6f1e6" opacity=".85" />
        <rect x="230" y="318" width="180" height="42" fill="#e8dcc6" opacity=".55" />
      </svg>
      <div className="absolute inset-0 flex flex-col justify-between p-4">
        <span className="inline-flex items-center gap-1.5 self-start rounded-md bg-white/70 px-2.5 py-1 text-[0.8125rem] font-bold text-primary-900">
          <i className={live ? 'size-2 rounded-full bg-[#ff5c7a]' : 'size-2 rounded-full bg-[#aaa]'} />
          {tag}
        </span>
        <div className="text-center">
          <b className="block text-[clamp(1.125rem,2.6vw,1.625rem)]">{title}</b>
          {detail ? <span className="text-[0.9375rem] opacity-85">{detail}</span> : null}
        </div>
        <div className="flex flex-wrap items-center justify-between gap-2.5 text-sm">
          <span>{note}</span>
          {action}
        </div>
      </div>
    </div>
  )
}
