import { useId, type ReactNode } from 'react'
import { cn } from '@app/utilities/cn'
import { claimTitleSlot } from '../layout/pageHeaderSlot'
import { defaultSectionIcon } from './sectionIcon'

/** One panel for a whole form page: its sections are separated by hairlines inside the one surface, not drawn as cards of their own. */
export function FormPanel({ children, footer }: { children: ReactNode; /** The last part of the card, under the sections (the Save and Cancel bar of the form). */ footer?: ReactNode }) {
  return (
    <div className="divide-y divide-line-strong overflow-clip rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div ref={claimTitleSlot} className="empty:hidden" />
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
  title: string
  /** What the section is for, shown under the title. */
  description?: string
  icon?: ReactNode
  /** A control that applies to the whole section (Same As Physical Address), at the end of the title row. */
  actions?: ReactNode
  /** No inner padding: for a section inside a `PagePanel`, which already pads its content (My Giving recurring lists, owner request 2026-12-07). */
  flush?: boolean
  children: ReactNode
}

/** A titled group of fields inside a `FormPanel`: an outline icon, a bold title and a thick rule over the fields. */
export function FormPanelSection({ note, id, title, description, icon, actions, flush, children }: FormPanelSectionProps) {
  const headingId = useId()
  return (
    <section id={id} role="group" aria-labelledby={headingId} className={cn('min-w-0', !flush && 'px-3 py-2.5 sm:px-4')}>
      <div className="mb-1 flex flex-col gap-1 border-b-2 border-line-strong pb-1.5">
        <div className="flex items-center gap-2.5">
          <span className="flex text-primary-600 dark:text-primary-300 [&>svg]:size-5" aria-hidden>{icon ?? defaultSectionIcon(title)}</span>
          <h2 id={headingId} className="font-sans text-base leading-6 font-semibold text-fg">{title}</h2>
          {actions && <div className="ml-auto flex items-center gap-2">{actions}</div>}
        </div>
        {description && <p className="text-[13px] leading-5 text-fg-muted">{description}</p>}
      </div>
      <div className="flex min-w-0 flex-col gap-3">{note}{children}</div>
    </section>
  )
}
