import type { ReactNode } from 'react'

/** The heading of a whole dashboard section (Spiritual Life, Parish Life, Quick Access): an h2 of 24 px set straight on the page, with an optional supporting line and one action at its end. */
export function SectionHeading({ id, title, description, actions }: { id?: string; title: string; description?: string; actions?: ReactNode }) {
  return (
    <div className="flex flex-wrap items-end justify-between gap-x-4 gap-y-1">
      <div className="min-w-0">
        <h2 id={id} className="font-sans text-xl leading-7 font-bold! tracking-tight text-fg">{title}</h2>
        {description ? <p className="text-sm text-fg-muted">{description}</p> : null}
      </div>
      {actions}
    </div>
  )
}
