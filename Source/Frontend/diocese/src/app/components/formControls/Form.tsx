import { Check, ChevronDown, Info } from '@app/components/icons/fontAwesome'
import { createContext, useContext, useEffect, useId, useRef, useState, type FormEventHandler, type ReactNode } from 'react'
import { Alert } from '@app/components/ui/Alert'
import { inActionOrder } from '@app/components/ui/actionOrder'
import { Tooltip } from '@app/components/ui/Tooltip'

/** How far the required fields of a section are filled: shown at the end of its header. */
export interface SectionProgress {
  done: number
  total: number
}
import { CARD_SPACING, CARD_SURFACE, type CardLevel } from '@app/components/ui/Card'
import { useUnsavedChangesGuard } from '@app/hooks/useUnsavedChangesGuard'
import { cn } from '@app/utilities/cn'
import { FormReadOnlyContext } from './FormReadOnly'

/** Counts the submits of the surrounding form: a section that was folded opens again on each, so a field with an error is never hidden. */
const FormSubmitContext = createContext(0)

export interface FormProps {
  /** Id of the form (`formUser`). */
  id?: string
  onSubmit: FormEventHandler<HTMLFormElement>
  /** A failure of the whole submit (the API's message, unchanged), shown above the fields. */
  error?: string
  /** The title of that alert: the page title, as in a toast (rule F-11). */
  errorTitle?: string
  /** The form holds unsaved changes (react-hook-form `formState.isDirty`): leaving the page asks first. */
  dirty?: boolean
  /** The form is being saved (`formState.isSubmitting`): navigation after a successful save is not blocked. */
  submitting?: boolean
  /** View-only: every bound control is disabled and a note says so. The page hides its Save button. */
  readOnly?: boolean
  children: ReactNode
}

/** `<form>` with `noValidate` (zod owns validation, so the browser's own bubbles stay out of the way), a top error slot, an unsaved-changes guard and a view-only mode. */
export function Form({ id, onSubmit, error, errorTitle, dirty, submitting, readOnly, children }: FormProps) {
  const guard = useUnsavedChangesGuard({ dirty: dirty ?? false, submitting })
  const errorRef = useRef<HTMLDivElement>(null)

  // The Save bar is at the bottom of a long form: when a refused save puts its message at the top, bring the message into view.
  useEffect(() => {
    if (error) errorRef.current?.scrollIntoView({ block: 'center', behavior: 'smooth' })
  }, [error])

  const [submits, setSubmits] = useState(0)
  return (
    <FormReadOnlyContext.Provider value={readOnly ?? false}>
      <FormSubmitContext.Provider value={submits}>
      <form id={id} onSubmit={(event) => { setSubmits((count) => count + 1); onSubmit(event) }} noValidate data-readonly={readOnly ? 'true' : undefined} className="flex flex-col gap-5">
        {readOnly && <Alert tone="info">You have view-only access to this record.</Alert>}
        {error && <div ref={errorRef}><Alert tone="danger" title={errorTitle}>{error}</Alert></div>}
        {children}
      </form>
      </FormSubmitContext.Provider>
      {guard}
    </FormReadOnlyContext.Provider>
  )
}

/**
 * A titled group of fields inside a form, drawn as a card of its own level: a primary section has a full-width header band (icon tile, title, and the description as an info icon with a tooltip) over the fields; the others have the heading above the fields with a rule under it (`primary` on the page, `secondary` inside a primary card, `tertiary` inside
 * a secondary one). `id` is the section id (`sectionAddress`). A primary section folds (see `FoldingSection`).
 */
type HeadingTag = 'h2' | 'h3' | 'h4'

/** The chip at the end of a section header: a ring-less count while required fields are open, a green tick when every one is filled. Announced politely. */
function SectionStatus({ progress }: { progress: SectionProgress }) {
  const complete = progress.done >= progress.total
  return (
    <span role="status" aria-live="polite" className={cn('inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-semibold whitespace-nowrap', complete ? 'bg-success-50 text-success-700 dark:bg-success-700/20 dark:text-success-400' : 'bg-surface text-fg-muted ring-1 ring-primary-100 dark:bg-primary-950 dark:ring-primary-800')}>
      {complete ? <><Check className="size-3.5" aria-hidden />Complete</> : `${String(progress.done)} Of ${String(progress.total)} Required`}
    </span>
  )
}

/**
 * A page-level panel that folds: the header is the control (icon tile, title, chevron) and a click or Enter folds the fields away, so a long form can be scanned and the
 * person sees only what they need. The fields stay mounted while folded (their values and errors are kept) and the panel opens again when the form is submitted.
 */
function FoldingSection({ id, headingId, Heading, title, description, icon, level, tile, progress, children }: { id?: string; headingId: string; Heading: HeadingTag; title: string; description?: string; icon?: ReactNode; level: CardLevel; tile: string; progress?: SectionProgress; children: ReactNode }) {
  const bodyId = useId()
  const submits = useContext(FormSubmitContext)
  const [open, setOpen] = useState(true)
  useEffect(() => {
    if (submits > 0) setOpen(true)
  }, [submits])
  const hasProgress = progress !== undefined && progress.total > 0
  const complete = hasProgress && progress.done >= progress.total
  return (
    <section id={id} role="group" aria-labelledby={headingId} className={cn('min-w-0 scroll-mt-20 overflow-hidden', CARD_SURFACE[level])}>
      <header className={cn('relative flex items-center gap-2 bg-gradient-to-r from-primary-50 via-primary-50/50 to-surface px-4 py-2.5 sm:px-5 dark:from-primary-950/50 dark:via-primary-950/20 dark:to-transparent', open && 'border-b border-primary-100 dark:border-line')}>
        {/* A colour edge that is blue while work is open and green once the required fields are filled, and a hairline under the header that fills with the progress. */}
        <span aria-hidden className={cn('absolute inset-y-0 left-0 w-1 transition-colors', complete ? 'bg-success-600' : 'bg-primary-600')} />
        {hasProgress && open && <span aria-hidden className={cn('absolute -bottom-px left-0 h-0.5 transition-[width] duration-300 motion-reduce:transition-none', complete ? 'bg-success-600' : 'bg-primary-600')} style={{ width: `${String(Math.round((progress.done / progress.total) * 100))}%` }} />}
        <button type="button" aria-expanded={open} aria-controls={bodyId} onClick={() => { setOpen((value) => !value) }} className="flex min-w-0 items-center gap-3 rounded-lg py-0.5 text-left focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none">
          {(icon || complete) && <span className={cn(tile, 'size-8 transition-colors', complete && 'bg-success-50 text-success-700 ring-success-200 dark:bg-success-700/20 dark:text-success-400 dark:ring-success-700/40')} aria-hidden>{complete ? <Check className="size-4" /> : icon}</span>}
          <Heading id={headingId} className="font-sans text-base leading-6 font-semibold tracking-tight text-fg">{title}</Heading>
        </button>
        {description && (
          <Tooltip content={description} side="bottom">
            <button type="button" aria-label={`About ${title}`} className="flex size-6 items-center justify-center rounded-full text-fg-subtle transition hover:bg-primary-100 hover:text-primary-700 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none dark:hover:bg-primary-950 dark:hover:text-primary-300">
              <Info className="size-4" aria-hidden />
            </button>
          </Tooltip>
        )}
        <span className="flex-1 self-stretch cursor-pointer" aria-hidden onClick={() => { setOpen((value) => !value) }} />
        {hasProgress && <SectionStatus progress={progress} />}
        <button type="button" aria-expanded={open} aria-controls={bodyId} aria-label={open ? `Collapse ${title}` : `Expand ${title}`} onClick={() => { setOpen((value) => !value) }} className="flex size-7 items-center justify-center rounded-full text-fg-muted transition hover:bg-surface-muted hover:text-fg focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none">
          <ChevronDown className={cn('size-4 transition-transform motion-reduce:transition-none', !open && '-rotate-90')} aria-hidden />
        </button>
      </header>
      <div id={bodyId} hidden={!open} className="flex min-w-0 flex-col gap-4 px-4 py-4 sm:px-5">{children}</div>
    </section>
  )
}

export function FormSection({ id, title, description, icon, level = 'primary', progress, children }: { id?: string; title: string; description?: string; icon?: ReactNode; level?: CardLevel; /** The required fields filled so far (a page-level section only): a chip in the header says "3 of 7 Required", or ticks once all are filled. */ progress?: SectionProgress; children: ReactNode }) {
  const headingId = useId()
  const Heading = level === 'primary' ? 'h2' : level === 'secondary' ? 'h3' : 'h4'
  const split = level === 'primary'
  const tile = 'flex shrink-0 items-center justify-center rounded-xl bg-surface text-primary-700 ring-1 ring-primary-100 dark:bg-primary-950 dark:text-primary-300 dark:ring-primary-800'
  if (split) return <FoldingSection id={id} headingId={headingId} Heading={Heading} title={title} description={description} icon={icon} level={level} tile={tile} progress={progress}>{children}</FoldingSection>
  return (
    <section id={id} role="group" aria-labelledby={headingId} className={cn('min-w-0', CARD_SURFACE[level], CARD_SPACING[level].body)}>
      <div className="grid gap-x-6 gap-y-4">
        <header className="flex flex-col gap-1.5 border-b border-line pb-3">
          <div className="flex items-center gap-2.5">
            {icon && <span className={cn(tile, 'size-8')} aria-hidden>{icon}</span>}
            <Heading id={headingId} className={CARD_SPACING[level].title}>{title}</Heading>
          </div>
          {description && <p className="text-sm text-fg-muted">{description}</p>}
        </header>
        <div className="flex min-w-0 flex-col gap-4">{children}</div>
      </div>
    </section>
  )
}

/** Fields laid out in columns that collapse on a phone: three to a row on a large screen by default, four (`cols={4}`) for a group of four or eight short fields, two for a dialog. */
export function FormGrid({ cols = 3, children }: { cols?: 1 | 2 | 3 | 4; children: ReactNode }) {
  // The columns follow the width of the grid's own box (a container query), so the same grid is right in a full-width form, beside a section title and in a dialog.
  const map = {
    1: 'grid-cols-1',
    2: 'grid-cols-1 @md:grid-cols-2',
    3: 'grid-cols-1 @md:grid-cols-2 @2xl:grid-cols-3',
    4: 'grid-cols-1 @md:grid-cols-2 @2xl:grid-cols-3 @4xl:grid-cols-4',
  }
  return <div className="@container"><div className={`grid gap-x-5 gap-y-4 ${map[cols]}`}>{children}</div></div>
}

/** A field that spans the full width of a `FormGrid`. */
export function FormSpan({ children }: { children: ReactNode }) {
  return <div className="col-span-full">{children}</div>
}

/**
 * Cancel / Save buttons. `bar` (the default, for a form page) is the Unified Directory action bar: the buttons centred (the status stays at the left edge, above the buttons on a phone), running to the edges of the page's
 * main card (it undoes the card's padding, so use it only as the last child of a form on a page), and sticky to the bottom of the window while the fields scroll. `inline` is the plain centred row for a dialog, a sign-in style page or a card inside a page.
 */
export function FormActions({ children, status, variant = 'bar' }: { children: ReactNode; /** Where the person stands (unsaved changes, saved): at the start of the bar, with the buttons at the end. */ status?: ReactNode; variant?: 'bar' | 'inline' }) {
  if (variant === 'inline') return <div className="flex flex-wrap items-center justify-end gap-2">{inActionOrder(children)}</div>
  return (
    <div className="sticky bottom-0 z-20 -mx-4 -mb-6 flex flex-col items-center gap-2 border-t border-line bg-surface/95 px-4 py-3 shadow-[0_-4px_16px_rgb(var(--shadow-color)/0.05)] backdrop-blur-md sm:-mx-6 sm:flex-row sm:justify-center lg:-mx-8 dark:bg-surface-raised/95">
      {status && <div className="min-w-0 sm:absolute sm:top-1/2 sm:left-6 sm:-translate-y-1/2 lg:left-8">{status}</div>}
      <div className="flex flex-wrap items-center justify-center gap-2">{inActionOrder(children)}</div>
    </div>
  )
}
