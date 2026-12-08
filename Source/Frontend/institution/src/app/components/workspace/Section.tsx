import { useId, type ReactNode } from 'react'
import { claimTitleSlot } from '../layout/pageHeaderSlot'

/**
 * The one panel of a read-only overview page, built like the form pages' panel: a white surface with a large radius, the page title band drawn at its top, and the sections inside it separated by
 * hairlines, not drawn as cards of their own. Light surface only: no gradient or dark band.
 */
export function SectionPanel({ children }: { children: ReactNode }) {
  return (
    <div className="divide-y divide-line-strong overflow-hidden rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div ref={claimTitleSlot} className="empty:hidden" />
      {children}
    </div>
  )
}

export interface SectionProps {
  /** Id of the section (`secParish360Clergy`). */
  id?: string
  title: string
  /** One short line under the title saying what the section holds; every section of a page has one. */
  description?: string
  /** An outline icon on a soft violet tile before the title (`<Icon as={Church} size="lg" />`); every section of a page has one. */
  icon?: ReactNode
  /** The end of the header row: a link such as View All. */
  actions?: ReactNode
  children?: ReactNode
}

/**
 * A titled part of a `SectionPanel`, the same look as a form section: a violet outline icon, a bold title and a 2 px rule over the content, with the actions at the end of the header row. The header
 * row has one fixed height, so every section of a page lines up whether or not it has an action.
 */
export function Section({ id, title, description, icon, actions, children }: SectionProps) {
  const headingId = useId()
  return (
    <section id={id} role="group" aria-labelledby={headingId} className="min-w-0 px-3 py-4 sm:px-5">
      <div className="mb-4 flex min-h-14 items-center gap-3 border-b-2 border-line-strong pb-3">
        {icon ? <span className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-primary-50 text-primary-600 ring-1 ring-primary-100 dark:bg-primary-950 dark:text-primary-300 dark:ring-primary-900" aria-hidden>{icon}</span> : null}
        <div className="min-w-0 flex-1">
          <h2 id={headingId} className="font-sans text-lg leading-6 font-bold text-fg">{title}</h2>
          {description ? <p className="text-[0.8125rem] leading-5 text-fg-muted">{description}</p> : null}
        </div>
        {actions ? <div className="flex shrink-0 flex-wrap items-center gap-2">{actions}</div> : null}
      </div>
      <div className="min-w-0">{children}</div>
    </section>
  )
}

/** Sections side by side inside a `SectionPanel` (equal widths, one vertical hairline between them from a wide screen up, stacked below it); a section the role may not see leaves the row to the others. */
export function SectionRow({ children }: { children: ReactNode }) {
  return <div className="grid divide-y divide-line-strong xl:auto-cols-fr xl:grid-flow-col xl:divide-x xl:divide-y-0">{children}</div>
}
