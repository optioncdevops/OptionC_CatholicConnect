import { Info } from 'lucide-react'
import { useEffect, useId, useRef, type FormEventHandler, type ReactNode } from 'react'
import { Alert } from '@app/components/ui/Alert'
import { Tooltip } from '@app/components/ui/Tooltip'
import { CARD_SPACING, CARD_SURFACE, type CardLevel } from '@app/components/ui/Card'
import { useUnsavedChangesGuard } from '@app/hooks/useUnsavedChangesGuard'
import { cn } from '@app/utilities/cn'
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
      <form id={id} onSubmit={onSubmit} noValidate data-readonly={readOnly ? 'true' : undefined} className="flex flex-col gap-6">
        {readOnly && <Alert tone="info">You have view-only access to this record.</Alert>}
        {error && <div ref={errorRef}><Alert tone="danger" title={errorTitle}>{error}</Alert></div>}
        {children}
      </form>
      {guard}
    </FormReadOnlyContext.Provider>
  )
}

/**
 * A titled group of fields inside a form, drawn as a card of its own level: a primary section has a full-width header band (icon tile, title, and the description as an info icon with a tooltip) over the fields; the others have the heading above the fields with a rule under it (`primary` on the page, `secondary` inside a primary card, `tertiary` inside
 * a secondary one). `id` is the section id (`sectionAddress`).
 */
export function FormSection({ id, title, description, icon, level = 'primary', children }: { id?: string; title: string; description?: string; icon?: ReactNode; level?: CardLevel; children: ReactNode }) {
  const headingId = useId()
  const Heading = level === 'primary' ? 'h2' : level === 'secondary' ? 'h3' : 'h4'
  const split = level === 'primary'
  const tile = 'flex shrink-0 items-center justify-center rounded-xl bg-primary-100 text-primary-700 dark:bg-primary-950 dark:text-primary-300'
  if (split) {
    return (
      <section id={id} role="group" aria-labelledby={headingId} className={cn('min-w-0 overflow-hidden', CARD_SURFACE[level])}>
        <header className="flex items-center gap-3 border-b border-line bg-surface-muted/60 px-4 py-2.5 sm:px-5">
          {icon && <span className={cn(tile, 'size-8')} aria-hidden>{icon}</span>}
          <div className="flex min-w-0 items-center gap-2">
            <Heading id={headingId} className="font-sans text-base leading-6 font-semibold tracking-tight text-fg">{title}</Heading>
            {description && (
              <Tooltip text={description} side="bottom">
                <button type="button" aria-label={`About ${title}`} className="flex size-6 items-center justify-center rounded-full text-fg-subtle transition hover:bg-primary-100 hover:text-primary-700 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none dark:hover:bg-primary-950 dark:hover:text-primary-300">
                  <Info className="size-4" aria-hidden />
                </button>
              </Tooltip>
            )}
          </div>
        </header>
        <div className="flex min-w-0 flex-col gap-4 px-4 py-4 sm:px-5">{children}</div>
      </section>
    )
  }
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
 * Cancel / Save buttons. `bar` (the default, for a form page) is the Unified Directory action bar: centred, running to the edges of the page's
 * main card (it undoes the card's padding, so use it only as the last child of a form on a page), and sticky to the bottom of the window while the fields scroll. `inline` is the plain centred row for a dialog, a sign-in style page or a card inside a page.
 */
export function FormActions({ children, status, variant = 'bar' }: { children: ReactNode; /** Where the person stands (unsaved changes, saved): at the start of the bar, with the buttons at the end. */ status?: ReactNode; variant?: 'bar' | 'inline' }) {
  if (variant === 'inline') return <div className="flex flex-wrap items-center justify-center gap-2">{children}</div>
  return (
    <div className={cn('sticky bottom-0 z-20 -mx-4 -mb-6 flex flex-wrap items-center gap-2 border-t border-line bg-surface/95 px-4 py-3 shadow-[0_-4px_16px_rgb(var(--shadow-color)/0.05)] backdrop-blur-md sm:-mx-6 lg:-mx-8 dark:bg-surface-raised/95', status ? 'justify-between' : 'justify-center')}>
      {status && <div className="min-w-0">{status}</div>}
      <div className="flex flex-wrap items-center justify-end gap-2">{children}</div>
    </div>
  )
}
