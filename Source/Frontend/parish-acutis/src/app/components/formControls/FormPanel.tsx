import { Check, Info } from '@app/components/icons/fontAwesome'
import { useId, type ReactNode } from 'react'
import { Tooltip } from '@app/components/ui/Tooltip'
import { claimTitleSlot } from '../layout/pageHeaderSlot'
import type { SectionProgress } from './Form'

export interface FormPanelProps {
  children: ReactNode
}

/** One panel for a whole form page: its sections are separated by hairlines inside the one white surface, not drawn as cards of their own. The first panel of a page also takes the page title as its top band (`PageHeader` draws into the empty slot at the top), so the title and the sections read as one panel. */
export function FormPanel({ children }: FormPanelProps) {
  return (
    <div className="divide-y divide-line overflow-hidden rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div ref={claimTitleSlot} className="empty:hidden" />
      {children}
    </div>
  )
}

export interface FormPanelSectionProps {
  /** Id of the section (`sectionBasicInformation`). */
  id?: string
  title: string
  /** What the section is for, shown as an info icon with a tooltip. */
  description?: string
  icon?: ReactNode
  /** The required fields filled so far: quiet text at the end of the header ("1 Of 3 Required"), a green tick once all are filled. */
  progress?: SectionProgress
  children: ReactNode
}

/** A titled group of fields inside a `FormPanel`: a small outline icon, a medium-weight title, an optional info tooltip and the required count, over a thin rule, then the fields. */
export function FormPanelSection({ id, title, description, icon, progress, children }: FormPanelSectionProps) {
  const headingId = useId()
  const hasProgress = progress !== undefined && progress.total > 0
  const complete = hasProgress && progress.done >= progress.total
  return (
    <section id={id} role="group" aria-labelledby={headingId} className="min-w-0 px-5 py-5 sm:px-6">
      <div className="mb-4 flex items-center gap-2 border-b border-line pb-2.5">
        {icon && <span className="flex text-primary-600 dark:text-primary-300 [&>svg]:size-5" aria-hidden>{icon}</span>}
        <h2 id={headingId} className="font-sans text-base leading-6 font-semibold text-fg">{title}</h2>
        {description && (
          <Tooltip content={description} side="bottom">
            <button type="button" aria-label={`About ${title}`} className="flex size-6 items-center justify-center rounded-full text-fg-subtle transition hover:bg-primary-50 hover:text-primary-700 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none dark:hover:bg-primary-950 dark:hover:text-primary-300">
              <Info className="size-4" aria-hidden />
            </button>
          </Tooltip>
        )}
        <span className="flex-1" />
        {hasProgress && (
          <span role="status" aria-live="polite" className={complete ? 'inline-flex items-center gap-1 text-sm font-medium text-success-700 dark:text-success-400' : 'text-sm text-fg-muted'}>
            {complete ? <><Check className="size-4" aria-hidden />Complete</> : `${String(progress.done)} Of ${String(progress.total)} Required`}
          </span>
        )}
      </div>
      <div className="flex min-w-0 flex-col gap-4">{children}</div>
    </section>
  )
}
