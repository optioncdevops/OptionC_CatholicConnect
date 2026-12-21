import { Check, Info } from '@app/components/icons/fontAwesome'
import { useCallback, useId, useMemo, useState, type ReactNode } from 'react'
import { INFO_TIP_CLASS, Tooltip } from '@app/components/ui/Tooltip'
import { claimTitleSlot } from '../layout/pageHeaderSlot'
import type { SectionProgress } from './Form'
import { SectionProgressContext, type ReportRequired } from './FormProgress'
import { defaultSectionIcon } from './sectionIcon'

export interface FormPanelProps {
  children: ReactNode
  /** The last part of the card, under the sections (the Save and Cancel bar of the form). */
  footer?: ReactNode
}

/** One panel for a whole form page: its sections are separated by hairlines inside the one white surface, not drawn as cards of their own. The first panel of a page also takes the page title as its top band (`PageHeader` draws into the empty slot at the top), so the title and the sections read as one panel. */
export function FormPanel({ children, footer }: FormPanelProps) {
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
  /** The section title; left out, the section has no header (a form that is one group of fields, where a title would only repeat the page). */
  title?: string
  /** What the section is for, shown as an info icon with a tooltip. */
  description?: string
  icon?: ReactNode
  /** The required fields filled so far: quiet text at the end of the header ("1 Of 3 Required"), a green tick once all are filled. */
  progress?: SectionProgress
  children: ReactNode
}

/** A titled group of fields inside a `FormPanel` (the header counts its required fields by itself: "1 Of 3 Required", a tick when all are filled): a small outline icon, a medium-weight title, an optional info tooltip and the required count, over a thin rule, then the fields. */
export function FormPanelSection({ note, id, title, description, icon, progress: given, children }: FormPanelSectionProps) {
  const headingId = useId()
  // The required fields inside report whether they hold a value; the header counts them unless the page passes its own `progress`.
  const [filled, setFilled] = useState<Record<string, boolean>>({})
  const [invalid, setInvalid] = useState<Record<string, true>>({})
  const report = useCallback<ReportRequired>((key, value, hasError) => {
    setFilled((previous) => {
      if (value === undefined) {
        if (!(key in previous)) return previous
        const next = { ...previous }
        delete next[key]
        return next
      }
      return previous[key] === value ? previous : { ...previous, [key]: value }
    })
    setInvalid((previous) => {
      if (hasError) return previous[key] ? previous : { ...previous, [key]: true }
      if (!(key in previous)) return previous
      const next = { ...previous }
      delete next[key]
      return next
    })
  }, [])
  const counted = useMemo<SectionProgress>(() => { const values = Object.values(filled); return { done: values.filter(Boolean).length, total: values.length } }, [filled])
  const progress = given ?? counted
  const hasProgress = progress !== undefined && progress.total > 0
  // A field of the section that shows an error (an invalid web address that is not required) keeps the header from saying Complete.
  const complete = hasProgress && progress.done >= progress.total && Object.keys(invalid).length === 0
  return (
    <section id={id} role="group" aria-labelledby={title ? headingId : undefined} className={title ? "min-w-0 px-3 py-3 sm:px-4" : "min-w-0 px-3 py-4 sm:px-4 sm:py-5"}>
      {title ? <div className="mb-4 flex items-center gap-2.5 border-b-2 border-line-strong pb-3">
        <span className="flex text-primary-600 dark:text-primary-300 [&>svg]:size-6" aria-hidden>{icon ?? defaultSectionIcon(title)}</span>
        <div className="flex items-center gap-1">
          <h2 id={headingId} className="font-sans text-lg leading-7 font-bold text-fg">{title}</h2>
          {description && (
            <Tooltip content={description} side="top" className={INFO_TIP_CLASS}>
              <button type="button" aria-label={`About ${title}`} className="info-trigger">
                <Info className="info-icon" aria-hidden />
              </button>
            </Tooltip>
          )}
        </div>
        <span className="flex-1" />
        {hasProgress && (
          <span role="status" aria-live="polite" className={complete ? 'inline-flex items-center gap-1 text-sm font-medium text-success-700 in-data-[readonly=true]:hidden dark:text-success-400' : 'text-sm text-fg-muted in-data-[readonly=true]:hidden'}>
            {complete ? <><Check className="size-4" aria-hidden />Complete</> : `${String(progress.done)} Of ${String(progress.total)} Required`}
          </span>
        )}
      </div> : null}
      <SectionProgressContext.Provider value={report}><div className="flex min-w-0 flex-col gap-4">{note}{children}</div></SectionProgressContext.Provider>
    </section>
  )
}
