import type { ReactNode } from 'react'

export interface WallCardProps {
  id?: string
  /** The category badge above the text. */
  badge: ReactNode
  /** The intention, set in the serif face. */
  text: string
  /** The first footer line (`Karen M. · Dec 7`). */
  meta: string
  /** The second footer line (`38 praying`). */
  count: string
  /** The button or tag at the right of the footer. */
  action?: ReactNode
}

/** One intention of the prayer wall: a badge, the intention in serif type, and a footer with who and when, how many are praying, and the I Prayed button. */
export function WallCard({ id, badge, text, meta, count, action }: WallCardProps) {
  return (
    <article id={id} className="flex flex-col gap-2 rounded-xl border border-line bg-surface p-3.5 dark:bg-surface-raised">
      <span>{badge}</span>
      <p className="flex-1 font-heading text-base leading-relaxed text-fg">{text}</p>
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1.5 text-[0.8125rem] text-fg-muted">
        <span>{meta}</span>
        <span>{count}</span>
        {action ? <span className="ml-auto">{action}</span> : null}
      </div>
    </article>
  )
}
