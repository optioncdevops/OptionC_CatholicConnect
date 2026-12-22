import { Check, Info } from '@app/components/icons/fontAwesome'
import { Children, createContext, useCallback, useContext, useId, useMemo, useState, type ReactNode } from 'react'
import { INFO_TIP_CLASS, Tooltip } from '@app/components/ui/Tooltip'
import { cn } from '@app/utilities/cn'
import { claimTitleSlot } from '../layout/pageHeaderSlot'
import { ROW_SPACING } from './rowSpacing'
import { useModalLayout } from '../ui/modalLayout'
import { PortalCard } from '../portal/PortalCard'
import type { SectionProgress } from './Form'
import { SectionProgressContext, type ReportRequired } from './FormProgress'
import { defaultSectionIcon } from './sectionIcon'

/**
 * The body of a section: 20 px above, below, at the sides and under every row of controls. A field's message line is shortened so it takes exactly that space under
 * the control (an error makes its row a little taller); a cell without one (a switch, a checkbox, an editor) gets the same margin, and the grid adds no row gap.
 * A section that ends in fields drops its own bottom padding; anything else at the end (a table, an alert) keeps it.
 */
const SECTION_BODY = [
  'flex min-w-0 flex-col gap-4 py-5!',
  ROW_SPACING,
  '[&>*:has(.min-h-5)+*]:-mt-4',
  '[&:has(>:last-child_.grid_.min-h-5,>.min-h-5:last-child,>:last-child>.min-h-5:last-child)]:pb-0!',
].join(' ')

/** True in a panel that holds one section: a card inside the card would only repeat the frame. */
const SoleSectionContext = createContext(false)

export interface FormPanelProps {
  children: ReactNode
  /** The last part of the card, under the sections (the Save and Cancel bar of the form). */
  footer?: ReactNode
}

/** One panel for a whole form page: its sections are separated by hairlines inside the one white surface, not drawn as cards of their own. The first panel of a page also takes the page title as its top band (`PageHeader` draws into the empty slot at the top), so the title and the sections read as one panel. */
export function FormPanel({ children, footer }: FormPanelProps) {
  const sole = Children.toArray(children).length === 1
  // A dialog is already the panel: no second frame or tint inside it.
  if (useModalLayout()) return <div className="flex min-w-0 flex-col gap-4">{children}{footer}</div>
  return (
    <div className="overflow-clip rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div ref={claimTitleSlot} className="border-b border-line-strong empty:hidden" />
      <SoleSectionContext.Provider value={sole}>
        <div className={cn('flex min-w-0 flex-col gap-4', !sole && 'bg-surface-muted/50 p-3 sm:p-4 dark:bg-transparent')}>{children}</div>
      </SoleSectionContext.Provider>
      {/* The wrapper is the sticky box: a sticky bar inside a wrapper of its own height can never move. */}
      {footer ? <div className="sticky bottom-0 z-20 border-t border-line-strong [@media(max-height:30rem)]:static">{footer}</div> : null}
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
  const sole = useContext(SoleSectionContext)
  const headingId = useId()
  const actions = <>{description && (
    <Tooltip content={description} side="top" className={INFO_TIP_CLASS}>
      <button type="button" aria-label={`About ${title ?? 'This Section'}`} className="info-trigger">
        <Info className="info-icon" aria-hidden />
      </button>
    </Tooltip>
  )}{status}</>
  const body = <SectionProgressContext.Provider value={report}><div className={cn(SECTION_BODY, sole && 'px-4 sm:px-5')}>{note}{children}</div></SectionProgressContext.Provider>
  // The only section of a panel has no card of its own: a plain heading over the fields.
  if (sole) {
    return (
      <section id={id} aria-labelledby={title ? headingId : undefined} className="flex min-w-0 flex-col">
        {title && (
          <header className="flex items-center justify-between gap-3 px-4 pt-4 sm:px-5">
            <h3 id={headingId} className="min-w-0 font-sans text-base leading-6 font-semibold! tracking-tight text-fg">{title}</h3>
            <div className="flex shrink-0 items-center gap-2">{actions}</div>
          </header>
        )}
        {body}
      </section>
    )
  }
  // A form section is a dashboard-style card: the tinted one-line header (icon tile, title, info tip, required count) over the fields (2026-12-18).
  return (
    <PortalCard
      id={id}
      title={title}
      icon={title ? <span className="flex [&>svg]:size-4">{icon ?? defaultSectionIcon(title)}</span> : undefined}
      actions={actions}
    >
      {body}
    </PortalCard>
  )
}
