import { useId, type ReactNode } from 'react'
import { claimTitleSlot } from '../layout/pageHeaderSlot'
import { defaultSectionIcon } from './sectionIcon'

/** One panel for a whole form page: its sections are separated by hairlines inside the one surface, not drawn as cards of their own. `flat` draws no surface of its own (no border, corners or shadow): the form sits inside a box the page already has, such as the tab box of an event. */
export function FormPanel({ children, footer, flat, note }: { children: ReactNode; /** An information note drawn under the page title band, above the first section (the event summary of an event page). */ note?: ReactNode; /** The last part of the card, under the sections (the Save and Cancel bar of the form). */ footer?: ReactNode; flat?: boolean }) {
  return (
    <div className={flat ? 'divide-y divide-line-strong' : 'divide-y divide-line-strong overflow-clip rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised'}>
      <div ref={claimTitleSlot} className="empty:hidden" />
      {note && <div className="px-3 pt-3 pb-1 sm:px-4">{note}</div>}
      {children}
      {footer}
    </div>
  )
}

export interface FormPanelSectionProps {
  /** An information note (the view-only note of a form) shown under the section title and rule, above the fields. */
  note?: ReactNode
  /** Id of the section (`sectionBasicInformation`). */
  id?: string
  /** Left out, the section has no heading (a panel whose title band already names it). */
  title?: string
  /** What the section is for, shown under the title. */
  description?: string
  icon?: ReactNode
  children: ReactNode
}

/** A titled group of fields inside a `FormPanel`: an outline icon, a bold title and a thick rule over the fields. */
export function FormPanelSection({ note, id, title, description, icon, children }: FormPanelSectionProps) {
  const headingId = useId()
  return (
    <section id={id} role="group" aria-labelledby={title ? headingId : undefined} className="min-w-0 px-3 py-2.5 sm:px-4">
      {title && (
        <div className="mb-1 flex flex-col gap-1 border-b-2 border-line-strong pb-1.5">
          <div className="flex items-center gap-2.5">
            <span className="flex text-primary-600 dark:text-primary-300 [&>svg]:size-5" aria-hidden>{icon ?? defaultSectionIcon(title)}</span>
            <h2 id={headingId} className="font-sans text-base leading-6 font-semibold text-fg">{title}</h2>
          </div>
          {description && <p className="text-[13px] leading-5 text-fg-muted">{description}</p>}
        </div>
      )}
      <div className="flex min-w-0 flex-col gap-3">{note}{children}</div>
    </section>
  )
}
