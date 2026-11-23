import { Children, isValidElement, useEffect, useId, useRef, type FormEventHandler, type ReactElement, type ReactNode } from 'react'
import { Alert } from '@app/components/ui/Alert'
import { inActionOrder } from '@app/components/ui/actionOrder'

/** How far the required fields of a section are filled: shown at the end of its header. */
export interface SectionProgress {
  done: number
  total: number
}
import { CARD_SPACING, CARD_SURFACE, type CardLevel } from '@app/components/ui/Card'
import { useUnsavedChangesGuard } from '@app/hooks/useUnsavedChangesGuard'
import { cn } from '@app/utilities/cn'
import { FormPanel, FormPanelSection } from './FormPanel'
import { FormReadOnlyContext } from './FormReadOnly'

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

/** The props of a page-level section, read from the element when the form gathers its sections into one panel. */
type SectionElementProps = { id?: string; title: string; description?: string; icon?: ReactNode; level?: CardLevel; progress?: SectionProgress; children: ReactNode }

/**
 * Gathers the page-level `FormSection`s that sit next to each other directly in a form into ONE `FormPanel` (the sections become its hairline-separated parts), so a form page reads as a single
 * panel the way Diocese Details does. Anything else (a note, an alert, the action bar, a section wrapped in another element) stays where it is and ends the group.
 */
function groupSections(children: ReactNode): ReactNode[] {
  const out: ReactNode[] = []
  let group: ReactElement<SectionElementProps>[] = []
  const flush = () => {
    if (group.length === 0) return
    out.push(
      <FormPanel key={`panel${String(out.length)}`}>
        {group.map((section) => (
          <FormPanelSection key={section.key ?? section.props.title} id={section.props.id} title={section.props.title} description={section.props.description} icon={section.props.icon} progress={section.props.progress}>{section.props.children}</FormPanelSection>
        ))}
      </FormPanel>,
    )
    group = []
  }
  for (const child of Children.toArray(children)) {
    if (isValidElement<SectionElementProps>(child) && child.type === FormSection && (child.props.level ?? 'primary') === 'primary') group.push(child)
    else {
      flush()
      out.push(child)
    }
  }
  flush()
  return out
}

/** `<form>` with `noValidate` (zod owns validation, so the browser's own bubbles stay out of the way), a top error slot, an unsaved-changes guard and a view-only mode. */
export function Form({ id, onSubmit, error, errorTitle, dirty, submitting, readOnly, children }: FormProps) {
  const guard = useUnsavedChangesGuard({ dirty: dirty ?? false, submitting })
  const errorRef = useRef<HTMLDivElement>(null)

  // The Save bar is at the bottom of a long form: when a refused save puts its message at the top, bring the message into view.
  useEffect(() => {
    if (error) errorRef.current?.scrollIntoView({ block: 'center', behavior: 'smooth' })
  }, [error])

  return (
    <FormReadOnlyContext.Provider value={readOnly ?? false}>
      <form id={id} onSubmit={onSubmit} noValidate data-readonly={readOnly ? 'true' : undefined} className="flex flex-col gap-5">
        {readOnly && <Alert tone="info">You have view-only access to this record.</Alert>}
        {error && <div ref={errorRef}><Alert tone="danger" title={errorTitle}>{error}</Alert></div>}
        {groupSections(children)}
      </form>
      {guard}
    </FormReadOnlyContext.Provider>
  )
}

/**
 * A titled group of fields inside a form: a page-level (primary) section is the common panel (`FormPanel` with one `FormPanelSection`: a gradient-free icon, the title, the description as an info
 * tooltip, the required count and a thin rule over the fields), so every form page has the same section look and sections of a page stack as equal panels. A secondary or tertiary section is a
 * lighter card inside a card (the heading above the fields with a rule under it). `id` is the section id (`sectionAddress`).
 */

export function FormSection({ id, title, description, icon, level = 'primary', progress, children }: { id?: string; title: string; description?: string; icon?: ReactNode; level?: CardLevel; /** The required fields filled so far (a page-level section only): a chip in the header says "3 of 7 Required", or ticks once all are filled. */ progress?: SectionProgress; children: ReactNode }) {
  const headingId = useId()
  const Heading = level === 'primary' ? 'h2' : level === 'secondary' ? 'h3' : 'h4'
  const tile = 'flex shrink-0 items-center justify-center rounded-xl bg-surface text-primary-700 ring-1 ring-primary-100 dark:bg-primary-950 dark:text-primary-300 dark:ring-primary-800'
  if (level === 'primary') return <FormPanel><FormPanelSection id={id} title={title} description={description} icon={icon} progress={progress}>{children}</FormPanelSection></FormPanel>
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
