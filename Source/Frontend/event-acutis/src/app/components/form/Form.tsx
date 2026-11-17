import type { FormEventHandler, ReactNode } from 'react'
import { Alert } from '@app/components/ui/Alert'
import { CARD_SPACING, CARD_SURFACE, type CardLevel } from '@app/components/ui/Card'
import { cn } from '@app/utilities/cn'

export interface FormProps {
  /** Id of the form (`formUser`). */
  id?: string
  onSubmit: FormEventHandler<HTMLFormElement>
  /** A failure of the whole submit (the API's message, unchanged), shown above the fields. */
  error?: string
  /** The title of that alert: the page title, as in a toast (rule F-11). */
  errorTitle?: string
  children: ReactNode
}

/** `<form>` with `noValidate` (zod owns validation, so the browser's own bubbles stay out of the way) and a top error slot. */
export function Form({ id, onSubmit, error, errorTitle, children }: FormProps) {
  return (
    <form id={id} onSubmit={onSubmit} noValidate className="flex flex-col gap-6">
      {error && <Alert tone="danger" title={errorTitle}>{error}</Alert>}
      {children}
    </form>
  )
}

/**
 * A titled group of fields inside a form, drawn as a card of its own level (`primary` on the page, `secondary` inside a primary card, `tertiary` inside
 * a secondary one). `id` is the section id (`sectionAddress`).
 */
export function FormSection({ id, title, description, level = 'primary', children }: { id?: string; title: string; description?: string; level?: CardLevel; children: ReactNode }) {
  return (
    <fieldset id={id} className={cn('flex min-w-0 flex-col gap-4', CARD_SURFACE[level], CARD_SPACING[level].body)}>
      <legend className="px-1 text-sm font-semibold text-fg">{title}</legend>
      {description && <p className="-mt-2 text-sm text-fg-muted">{description}</p>}
      {children}
    </fieldset>
  )
}

/** Fields laid out in columns that collapse on a phone: three to a row on a large screen by default, four (`cols={4}`) for a group of four or eight short fields, two for a dialog. */
export function FormGrid({ cols = 3, children }: { cols?: 1 | 2 | 3 | 4; children: ReactNode }) {
  const map = { 1: 'grid-cols-1', 2: 'grid-cols-1 md:grid-cols-2', 3: 'grid-cols-1 md:grid-cols-2 lg:grid-cols-3', 4: 'grid-cols-1 md:grid-cols-2 xl:grid-cols-4' }
  return <div className={`grid gap-4 ${map[cols]}`}>{children}</div>
}

/** A field that spans the full width of a `FormGrid`. */
export function FormSpan({ children }: { children: ReactNode }) {
  return <div className="col-span-full">{children}</div>
}

/**
 * Cancel / Save buttons. `bar` (the default, for a form page) is the Unified Directory action bar: centred, running to the edges of the page's
 * main card (it undoes the card's padding, so use it only as the last child of a form on a page), and sticky to the bottom of the window while the fields scroll. `inline` is the plain centred row for a dialog, a sign-in style page or a card inside a page.
 */
export function FormActions({ children, variant = 'bar' }: { children: ReactNode; variant?: 'bar' | 'inline' }) {
  if (variant === 'inline') return <div className="flex flex-wrap items-center justify-center gap-2">{children}</div>
  return <div className="sticky bottom-0 z-20 -mx-4 -mb-4 flex flex-wrap items-center justify-center gap-2 rounded-b-2xl border-t border-line bg-surface/95 px-4 py-3 shadow-[0_-8px_20px_rgb(var(--shadow-color)/0.08)] backdrop-blur-md sm:-mx-5 sm:-mb-5 dark:bg-surface-raised/95">{children}</div>
}
