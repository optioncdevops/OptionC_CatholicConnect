import type { ReactNode } from 'react'

export interface PortalSectionProps {
  id?: string
  title: string
  /** A small leading icon of the heading in the theme colour. */
  icon?: ReactNode
  /** The end of the heading row: one text link (View All, View Calendar). */
  actions?: ReactNode
  /** One supporting line under the heading (the dates). */
  description?: string
  children?: ReactNode
}

/** A titled part of a `PortalCard`: an h4 with an optional icon and one action at its end, then the content (no border and no background of its own; `PortalCard` draws the hairline between sections). */
export function PortalSection({ id, title, icon, actions, description, children }: PortalSectionProps) {
  return (
    <section id={id} aria-label={title} className="flex min-w-0 flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-1">
        <div className="flex min-w-0 items-center gap-2.5">
          {icon ? <span className="shrink-0 text-base text-primary-600 dark:text-primary-300" aria-hidden>{icon}</span> : null}
          <div className="min-w-0">
            <h4 className="font-sans text-base leading-6 font-semibold text-fg">{title}</h4>
            {description ? <p className="text-sm leading-5 text-fg-muted">{description}</p> : null}
          </div>
        </div>
        {actions}
      </div>
      {children}
    </section>
  )
}
