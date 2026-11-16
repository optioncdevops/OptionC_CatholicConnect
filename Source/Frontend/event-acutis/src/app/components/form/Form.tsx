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

/** Fields laid out in columns that collapse on a phone. */
export function FormGrid({ cols = 2, children }: { cols?: 1 | 2 | 3; children: ReactNode }) {
  const map = { 1: 'grid-cols-1', 2: 'grid-cols-1 md:grid-cols-2', 3: 'grid-cols-1 md:grid-cols-2 lg:grid-cols-3' }
  return <div className={`grid gap-4 ${map[cols]}`}>{children}</div>
}

/** A field that spans the full width of a `FormGrid`. */
export function FormSpan({ children }: { children: ReactNode }) {
  return <div className="col-span-full">{children}</div>
}

/** Submit / cancel buttons, right-aligned. */
export function FormActions({ children }: { children: ReactNode }) {
  return <div className="flex flex-wrap justify-end gap-2">{children}</div>
}
