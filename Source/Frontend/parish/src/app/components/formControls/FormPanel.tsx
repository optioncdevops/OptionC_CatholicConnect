import { Check, Info } from '@app/components/icons/fontAwesome'
import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { INFO_TIP_CLASS, Tooltip } from '@app/components/ui/Tooltip'
import { claimTitleSlot } from '../layout/pageHeaderSlot'
import { PortalCard } from '../portal/PortalCard'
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
    <div className="overflow-clip rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div ref={claimTitleSlot} className="border-b border-line-strong empty:hidden" />
      <div className="flex min-w-0 flex-col gap-4 bg-surface-muted/50 p-3 sm:p-4 dark:bg-transparent">{children}</div>
      {footer ? <div className="border-t border-line-strong">{footer}</div> : null}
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
  /** The required fields filled so far: quiet text at the end of the header ("1 of 3 required"), a green tick once all are filled. */
  progress?: SectionProgress
  children: ReactNode
}

/** A titled group of fields inside a `FormPanel` (the header counts its required fields by itself: "1 Of 3 Required", a tick when all are filled): a small outline icon, a medium-weight title, an optional info tooltip and the required count, over a thin rule, then the fields. */
export function FormPanelSection({ note, id, title, description, icon, progress: given, children }: FormPanelSectionProps) {
  // The required fields inside report whether they hold a value; the header counts them unless the page passes its own `progress`.
  const [filled, setFilled] = useState<Record<string, boolean>>({})
  const report = useCallback<ReportRequired>((key, value) => {
    setFilled((previous) => {
      if (value === undefined) {
        if (!(key in previous)) return previous
        const next = { ...previous }
        delete next[key]
        return next
      }
      return previous[key] === value ? previous : { ...previous, [key]: value }
    })
  }, [])
  const counted = useMemo<SectionProgress>(() => { const values = Object.values(filled); return { done: values.filter(Boolean).length, total: values.length } }, [filled])
  const progress = given ?? counted
  const hasProgress = progress !== undefined && progress.total > 0
  const complete = hasProgress && progress.done >= progress.total
  const status = hasProgress ? (
    <span role="status" aria-live="polite" className={complete ? 'inline-flex items-center gap-1 text-sm font-medium text-success-700 in-data-[readonly=true]:hidden dark:text-success-400' : 'text-sm text-fg-muted in-data-[readonly=true]:hidden'}>
      {complete ? <><Check className="size-4" aria-hidden />Complete</> : `${String(progress.done)} Of ${String(progress.total)} Required`}
    </span>
  ) : undefined
  // A form section is a dashboard-style card: the tinted one-line header (icon tile, title, info tip, required count) over the fields (2026-12-18).
  return (
    <PortalCard
      id={id}
      title={title}
      icon={title ? <span className="flex [&>svg]:size-4">{icon ?? defaultSectionIcon(title)}</span> : undefined}
      actions={<>{description && (
        <Tooltip content={description} side="top" className={INFO_TIP_CLASS}>
          <button type="button" aria-label={`About ${title ?? 'This Section'}`} className="info-trigger">
            <Info className="info-icon" aria-hidden />
          </button>
        </Tooltip>
      )}{status}</>}
    >
      <SectionProgressContext.Provider value={report}><div className="flex min-w-0 flex-col gap-4 pt-1!">{note}{children}</div></SectionProgressContext.Provider>
    </PortalCard>
  )
}
