import { Children, cloneElement, isValidElement, useEffect, useId, useRef, type FormEventHandler, type ReactElement, type ReactNode } from 'react'
import { PagePanel } from '@app/components/layout/PagePanel'
import { Show } from '@app/components/layout/primitives'
import { inActionOrder } from '@app/components/ui/actionOrder'
import { Alert } from '@app/components/ui/Alert'
import { useModalLayout } from '@app/components/ui/Modal'
import { CARD_SPACING, CARD_SURFACE, PrimaryCard, SecondaryCard, type CardLevel } from '@app/components/ui/Card'
import { useUnsavedChangesGuard } from '@app/hooks/useUnsavedChangesGuard'
import { cn } from '@app/utilities/cn'
import { FormPanel, FormPanelSection } from './FormPanel'
import { FormReadOnlyContext } from './FormReadOnly'
import { FormRequiredNote } from './FormRequiredNote'

export interface FormProps {
  /** An extra information note for the form (a read-only or workflow note): drawn with the view-only note inside the first section, under its title, above the fields. */
  note?: ReactNode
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
  /** Tight spacing between the fields of a short stack, as on the sign-in page. */
  compact?: boolean
  /** The form panel draws no surface of its own: the form sits inside a box the page already has (the tab box of an event). */
  flat?: boolean
  children: ReactNode
}

/** True when the element is of that component, by identity or by display name: after a hot reload during development a page may still hold the previous copy of a component, and the form must not stop recognising its sections then. */
const isOfType = (node: ReactElement, component: unknown, name: string): boolean => node.type === component || (typeof node.type === 'function' && (node.type as { displayName?: string }).displayName === name)

/** The props of a page-level section, read from the element when the form gathers its sections into one panel. */
type SectionElementProps = { id?: string; title?: string; description?: string; icon?: ReactNode; level?: CardLevel; children: ReactNode }

/**
 * Gathers the page-level `FormSection`s that sit next to each other directly in a form into ONE `FormPanel` (the sections become its hairline-separated parts), so a form page reads as a single
 * panel the way Diocese Details does. A section inside a `Show` joins the panel when the condition holds, and the required-field note never ends the group. The action bar (`FormActions`) right after the sections becomes the footer of that panel.
 * Anything else (an alert, a section wrapped in another element) stays where it is and ends the group.
 */
function groupSections(children: ReactNode, noteSlot: { node?: ReactNode }, flat?: boolean): ReactNode[] {
  const out: ReactNode[] = []
  let group: ReactElement<SectionElementProps>[] = []
  // The action bar that follows the sections becomes the footer of the panel (it sits inside the card, not under it).
  let footer: ReactNode = null
  // The view-only note goes inside the first section of the first panel, under its title and rule, above its fields.
  const takeNote = () => {
    const node = noteSlot.node
    noteSlot.node = undefined
    return node
  }
  const flush = () => {
    if (group.length === 0) return
    out.push(
      <FormPanel key={`panel${String(out.length)}`} footer={footer} flat={flat}>
        {group.map((section, index) => (
          <FormPanelSection note={index === 0 ? takeNote() : undefined} key={section.key ?? section.props.title} id={section.props.id} title={section.props.title} description={section.props.description} icon={section.props.icon}>{section.props.children}</FormPanelSection>
        ))}
      </FormPanel>,
    )
    group = []
    footer = null
  }
  // A `Show` that holds only the action bar (`<Show when={canWrite}><FormActions>...`) is the bar too.
  const isShownBar = (node: ReactNode): node is ReactElement<{ children: ReactElement<{ variant?: string }> }> => {
    if (!isValidElement<{ children?: ReactNode }>(node) || !isOfType(node, Show, 'Show')) return false
    const only = Children.toArray(node.props.children)
    const inner = only[0]
    return only.length === 1 && isValidElement<{ variant?: string }>(inner) && isOfType(inner, FormActions, 'FormActions') && (inner.props.variant ?? 'bar') === 'bar'
  }
  const isSection = (node: ReactNode): node is ReactElement<SectionElementProps> => isValidElement<SectionElementProps>(node) && isOfType(node, FormSection, 'FormSection') && (node.props.level ?? 'primary') === 'primary'
  // A bar that follows a card (PrimaryCard, SecondaryCard or FormPanel) with no footer yet becomes that card's footer: the bar never sits outside a card (F-21).
  const takeByPreviousCard = (bar: ReactNode): boolean => {
    const last = out[out.length - 1]
    if (!isValidElement<{ footer?: ReactNode }>(last) || last.props.footer !== undefined) return false
    if (!(isOfType(last, PrimaryCard, 'PrimaryCard') || isOfType(last, SecondaryCard, 'SecondaryCard') || isOfType(last, FormPanel, 'FormPanel') || isOfType(last, PagePanel, 'PagePanel'))) return false
    out[out.length - 1] = cloneElement(last, { footer: bar })
    return true
  }
  const visit = (nodes: ReactNode) => {
    for (const child of Children.toArray(nodes)) {
      if (isSection(child)) group.push(child)
      else if (isValidElement<{ when?: unknown; children?: ReactNode }>(child) && isOfType(child, Show, 'Show') && Children.toArray(child.props.children).every(isSection)) {
        if (child.props.when) visit(child.props.children)
      } else if (isValidElement(child) && isOfType(child, FormRequiredNote, 'FormRequiredNote')) out.push(child)
      else if (group.length === 0 && isValidElement<{ variant?: string }>(child) && isOfType(child, FormActions, 'FormActions') && (child.props.variant ?? 'bar') === 'bar' && takeByPreviousCard(cloneElement(child, { variant: 'footer' }))) continue
      else if (group.length === 0 && isShownBar(child) && takeByPreviousCard(cloneElement(child, undefined, cloneElement(Children.only(child.props.children), { variant: 'footer' })))) continue
      else if (group.length > 0 && isValidElement<{ variant?: string }>(child) && isOfType(child, FormActions, 'FormActions') && (child.props.variant ?? 'bar') === 'bar') footer = cloneElement(child, { variant: 'footer' })
      else if (group.length > 0 && isShownBar(child)) footer = cloneElement(child, undefined, cloneElement(Children.only(child.props.children), { variant: 'footer' }))
      else {
        flush()
        out.push(child)
      }
    }
  }
  visit(children)
  flush()
  return out
}

/** `<form>` with `noValidate` (zod owns validation, so the browser's own bubbles stay out of the way), a top error slot, an unsaved-changes guard and a view-only mode. */
export function Form({ id, onSubmit, error, errorTitle, dirty, submitting, readOnly, note, compact, flat, children }: FormProps) {
  const guard = useUnsavedChangesGuard({ dirty: dirty ?? false, submitting })
  const errorRef = useRef<HTMLDivElement>(null)

  // The Save bar is at the bottom of a long form: when a refused save puts its message at the top, bring the message into view.
  useEffect(() => {
    if (error) errorRef.current?.scrollIntoView({ block: 'center', behavior: 'smooth' })
  }, [error])

  // Drawn inside the first section when the form has one; above the sections only when it has none.
  const noteSlot: { node?: ReactNode } = { node: readOnly || note ? <>{readOnly && <Alert tone="info">You have view-only access to this record.</Alert>}{note}</> : undefined }
  const body = groupSections(children, noteSlot, flat)

  return (
    <FormReadOnlyContext.Provider value={readOnly ?? false}>
      <form id={id} onSubmit={onSubmit} noValidate data-readonly={readOnly ? 'true' : undefined} className={cn('flex flex-col', compact ? 'gap-1.5' : 'gap-4')}>
        {noteSlot.node}
        {error && <div ref={errorRef}><Alert tone="danger" title={errorTitle}>{error}</Alert></div>}
        {body}
      </form>
      {guard}
    </FormReadOnlyContext.Provider>
  )
}

/**
 * A titled group of fields inside a form, drawn as a card of its own level: the title (with the icon and the optional description) is the header of the card, over a thin rule,
 * and the fields sit under it (owner request 2026-11-23: no column of text at the left; this copy differs from the other apps). The heading level follows the card level
 * (h2 primary, h3 secondary, h4 tertiary). `id` is the section id (`sectionAddress`).
 */
export function FormSection({ id, title, description, icon, footer, level = 'primary', children }: { id?: string; title?: string; description?: string; icon?: ReactNode; level?: CardLevel; /** The last part of the card of a page-level section: the Save and Cancel bar when this is the last section of the page (rule F-21). */ footer?: ReactNode; children: ReactNode }) {
  const headingId = useId()
  const Heading = level === 'primary' ? 'h2' : level === 'secondary' ? 'h3' : 'h4'
  if (level === 'primary') return <FormPanel footer={footer}><FormPanelSection id={id} title={title} description={description} icon={icon}>{children}</FormPanelSection></FormPanel>
  return (
    <section id={id} role="group" aria-labelledby={headingId} className={cn('min-w-0', CARD_SURFACE[level], CARD_SPACING[level].body)}>
      <div className="grid gap-y-4">
        <header className="flex flex-col gap-1 border-b border-line pb-3">
          <div className="flex items-center gap-2.5">
            {icon && <span className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-300" aria-hidden>{icon}</span>}
            <Heading id={headingId} className={CARD_SPACING[level].title}>{title}</Heading>
          </div>
          {description && <p className="text-sm text-fg-muted">{description}</p>}
        </header>
        <div className="flex min-w-0 flex-col gap-2">{children}</div>
      </div>
    </section>
  )
}

/** Fields laid out in columns that collapse on a phone: three to a row on a large screen by default, four (`cols={4}`) for a group of four or eight short fields, two for a dialog. */
export function FormGrid({ cols = 3, compact = false, children }: { cols?: 1 | 2 | 3 | 4; compact?: boolean; children: ReactNode }) {
  // The columns follow the width of the grid's own box (a container query), so the same grid is right in a full-width form, beside a section title and in a dialog.
  const map = {
    1: 'grid-cols-1',
    2: 'grid-cols-1 @md:grid-cols-2',
    3: 'grid-cols-1 @md:grid-cols-2 @2xl:grid-cols-3',
    4: 'grid-cols-1 @md:grid-cols-2 @2xl:grid-cols-3 @4xl:grid-cols-4',
  }
  // Labelled fields already reserve a line for feedback. In compact grids that line separates the rows.
  const spacing = compact ? 'gap-x-4 gap-y-0' : 'gap-x-4 gap-y-2.5'
  return <div className="@container"><div className={`grid ${spacing} ${map[cols]}`}>{children}</div></div>
}

/** A field that spans the full width of a `FormGrid`; `span` (2 or 3) makes it that many columns wide on a four-column grid and the full width below it. */
export function FormSpan({ children, span }: { children: ReactNode; span?: 2 | 3 }) {
  return <div className={span === 2 ? 'col-span-full @4xl:col-span-2' : span === 3 ? 'col-span-full @4xl:col-span-3' : 'col-span-full'}>{children}</div>
}

/**
 * Cancel / Save buttons. `bar` (the default, for a form page) is the action bar: the buttons of the normal size (36 px) and centred, with the primary action first and Cancel last, running to the edges of the page (it undoes the page padding; a bar that follows the sections of a form is drawn by `Form` as the footer of the card instead) and sticky to
 * the bottom of the window while the fields scroll. `centered` is the same plain row, centred (the Change Password card of My Profile). `inline` is the plain row at the right for a sign-in style page or a card inside a page (centred inside a dialog).
 */
export function FormActions({ children, variant = 'bar' }: { children: ReactNode; variant?: 'bar' | 'footer' | 'inline' | 'centered' }) {
  const inModal = useModalLayout()
  if (variant === 'centered') return <div className="flex flex-wrap items-center justify-center gap-2">{inActionOrder(children)}</div>
  if (variant === 'inline') return <div className={cn('flex flex-wrap items-center gap-2', inModal ? 'justify-center -mx-6 -mb-5 mt-2 border-t border-line-strong bg-surface-muted/60 px-6 py-2 dark:bg-surface' : 'justify-center')}>{inActionOrder(children)}</div>
  // `footer` is the bar as the last part of the form's card (`Form` sets it): the same centred buttons, sticky to the bottom of the window while the card is on screen, with no negative margins.
  if (variant === 'footer') return <div className="sticky bottom-0 z-20 [@media(max-height:30rem)]:static flex flex-wrap items-center justify-center gap-2 bg-surface/95 px-3 py-2 backdrop-blur-md sm:px-4 dark:bg-surface-raised/95">{inActionOrder(children)}</div>
  return (
    <div className="sticky bottom-0 z-20 [@media(max-height:30rem)]:static -mx-3 -mb-3 flex flex-wrap items-center justify-center gap-2 border-t border-line bg-surface/95 px-3 py-2 shadow-[0_-4px_16px_rgb(var(--shadow-color)/0.05)] backdrop-blur-md sm:-mx-4 lg:-mx-4 dark:bg-surface-raised/95">
      {inActionOrder(children)}
    </div>
  )
}

FormSection.displayName = 'FormSection'
