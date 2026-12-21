import { Children, cloneElement, isValidElement, useEffect, useId, useMemo, useRef, useState, type FormEventHandler, type ReactElement, type ReactNode } from 'react'
import { PagePanel } from '@app/components/layout/PagePanel'
import { Show } from '@app/components/layout/primitives'
import { Alert } from '@app/components/ui/Alert'
import { inActionOrder } from '@app/components/ui/actionOrder'
import { MODAL_ACTION_BAND, useModalLayout } from '@app/components/ui/modalLayout'

/** How far the required fields of a section are filled: shown at the end of its header. */
export interface SectionProgress {
  done: number
  total: number
}
import { CARD_SPACING, CARD_SURFACE, PrimaryCard, SecondaryCard, type CardLevel } from '@app/components/ui/Card'
import { useUnsavedChangesGuard } from '@app/hooks/useUnsavedChangesGuard'
import { cn } from '@app/utilities/cn'
import { FormPanel, FormPanelSection } from './FormPanel'
import { defaultSectionIcon } from './sectionIcon'
import { FormReadOnlyContext } from './FormReadOnly'
import { FormRequiredNote } from './FormRequiredNote'
import { FormStateContext } from './FormStatus'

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
  children: ReactNode
}

/** The props of a page-level section, read from the element when the form gathers its sections into one panel. */
type SectionElementProps = { id?: string; title: string; description?: string; icon?: ReactNode; level?: CardLevel; progress?: SectionProgress; children: ReactNode }

/**
 * Gathers the page-level `FormSection`s that sit next to each other directly in a form into ONE `FormPanel` (the sections become its hairline-separated parts), so a form page reads as a single
 * panel the way Diocese Details does. A section inside a `Show` joins the panel when the condition holds (and is left out when it does not), and the required-field note (drawn in the title band) never ends
 * the group. The action bar (`FormActions`) right after the sections becomes the footer of that panel. Anything else (an alert, a section wrapped in another element) stays where it is and ends the group.
 */
function groupSections(children: ReactNode, noteSlot: { node?: ReactNode }): ReactNode[] {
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
      <FormPanel key={`panel${String(out.length)}`} footer={footer}>
        {group.map((section, index) => (
          <FormPanelSection note={index === 0 ? takeNote() : undefined} key={section.key ?? section.props.title} id={section.props.id} title={section.props.title} description={section.props.description} icon={section.props.icon} progress={section.props.progress}>{section.props.children}</FormPanelSection>
        ))}
      </FormPanel>,
    )
    group = []
    footer = null
  }
  // A `Show` that holds only the action bar (`<Show when={canWrite}><FormActions>...`) is the bar too.
  const isShownBar = (node: ReactNode): node is ReactElement<{ children: ReactElement<{ variant?: string }> }> => {
    if (!isValidElement<{ children?: ReactNode }>(node) || (node.type !== Show && (node.type as { displayName?: string }).displayName !== 'Show')) return false
    const only = Children.toArray(node.props.children)
    const inner = only[0]
    return only.length === 1 && isValidElement<{ variant?: string }>(inner) && inner.type === FormActions && (inner.props.variant ?? 'bar') === 'bar'
  }
  const isSection = (node: ReactNode): node is ReactElement<SectionElementProps> => isValidElement<SectionElementProps>(node) && (node.type === FormSection || (node.type as { displayName?: string }).displayName === 'FormSection') && (node.props.level ?? 'primary') === 'primary'
  // A bar that follows a card (PrimaryCard, SecondaryCard or FormPanel) with no footer yet becomes that card's footer: the bar never sits outside a card (F-21).
  const takeByPreviousCard = (bar: ReactNode): boolean => {
    const last = out[out.length - 1]
    if (!isValidElement<{ footer?: ReactNode }>(last) || last.props.footer !== undefined) return false
    if (!(last.type === PrimaryCard || last.type === SecondaryCard || last.type === FormPanel || last.type === PagePanel)) return false
    out[out.length - 1] = cloneElement(last, { footer: bar })
    return true
  }
  const visit = (nodes: ReactNode) => {
    for (const child of Children.toArray(nodes)) {
      if (isSection(child)) group.push(child)
      else if (isValidElement<{ when?: unknown; children?: ReactNode }>(child) && (child.type === Show || (child.type as { displayName?: string }).displayName === 'Show') && Children.toArray(child.props.children).every(isSection)) {
        if (child.props.when) visit(child.props.children)
      } else if (isValidElement(child) && child.type === FormRequiredNote) out.push(child)
      else if (group.length === 0 && isValidElement<{ variant?: string }>(child) && child.type === FormActions && (child.props.variant ?? 'bar') === 'bar' && takeByPreviousCard(cloneElement(child, { variant: 'footer' }))) continue
      else if (group.length === 0 && isShownBar(child) && takeByPreviousCard(cloneElement(child, undefined, cloneElement(Children.only(child.props.children), { variant: 'footer' })))) continue
      else if (group.length > 0 && isValidElement<{ variant?: string }>(child) && child.type === FormActions && (child.props.variant ?? 'bar') === 'bar') footer = cloneElement(child, { variant: 'footer' })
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
export function Form({ id, onSubmit, error, errorTitle, dirty, submitting, readOnly, note, children }: FormProps) {
  const guard = useUnsavedChangesGuard({ dirty: dirty ?? false, submitting })
  const errorRef = useRef<HTMLDivElement>(null)
  // The last save worked: the form finished submitting with no error, and nothing has been edited since.
  const [saved, setSaved] = useState(false)
  const wasSubmitting = useRef(false)
  useEffect(() => {
    if (submitting) setSaved(false)
    else if (wasSubmitting.current && !error) setSaved(true)
    wasSubmitting.current = submitting ?? false
  }, [submitting, error])
  const state = useMemo(() => ({ tracked: dirty !== undefined, dirty: dirty ?? false, saved, readOnly: readOnly ?? false }), [dirty, saved, readOnly])

  // The Save bar is at the bottom of a long form: when a refused save puts its message at the top, bring the message into view.
  useEffect(() => {
    if (error) errorRef.current?.scrollIntoView({ block: 'center', behavior: 'smooth' })
  }, [error])

  // Drawn inside the first section when the form has one; above the sections only when it has none.
  const noteSlot: { node?: ReactNode } = { node: readOnly || note ? <>{readOnly && <Alert tone="info">You have view-only access to this record.</Alert>}{note}</> : undefined }
  const body = groupSections(children, noteSlot)

  // A field that holds text it could not read (a date typed as 02/30/2026) marks itself `data-entry-invalid` and shows its own message: the save is refused and
  // the field brought into view, instead of saving the form without that entry.
  const submit: FormEventHandler<HTMLFormElement> = (event) => {
    const refused = event.currentTarget.querySelector<HTMLElement>('[data-entry-invalid="true"]')
    if (refused) {
      event.preventDefault()
      refused.scrollIntoView({ block: 'center', behavior: 'smooth' })
      return
    }
    onSubmit(event)
  }

  return (
    <FormReadOnlyContext.Provider value={readOnly ?? false}>
      <FormStateContext.Provider value={state}>
      <form id={id} onSubmit={submit} noValidate data-readonly={readOnly ? 'true' : undefined} className="flex flex-col gap-5">
        {noteSlot.node}
        {error && <div ref={errorRef}><Alert tone="danger" title={errorTitle}>{error}</Alert></div>}
        {body}
      </form>
      {guard}
      </FormStateContext.Provider>
    </FormReadOnlyContext.Provider>
  )
}

/**
 * A titled group of fields inside a form: a page-level (primary) section is the common panel (`FormPanel` with one `FormPanelSection`: a gradient-free icon, the title, the description as an info
 * tooltip, the required count and a thin rule over the fields), so every form page has the same section look and sections of a page stack as equal panels. A secondary or tertiary section is a
 * flat group inside the panel (a smaller header than a page section (16 px semibold title, 20 px icon, a 1 px rule) so the levels read as levels, a hairline between groups); a tertiary one is a small card. `id` is the section id (`sectionAddress`).
 */

export function FormSection({ id, title, description, icon, footer, level = 'primary', progress, actions, children }: { id?: string; /** Controls at the end of the header of a secondary or tertiary section (an Add button). */ actions?: ReactNode; title: string; description?: string; icon?: ReactNode; level?: CardLevel; /** The required fields filled so far (a page-level section only): a chip in the header says "3 of 7 Required", or ticks once all are filled. */ progress?: SectionProgress; /** The last part of the card of a page-level section: the Save and Cancel bar when this is the last section of the page (rule F-21). */ footer?: ReactNode; children: ReactNode }) {
  const headingId = useId()
  const Heading = level === 'primary' ? 'h2' : level === 'secondary' ? 'h3' : 'h4'
  if (level === 'primary') return <FormPanel footer={footer}><FormPanelSection id={id} title={title} description={description} icon={icon} progress={progress}>{children}</FormPanelSection></FormPanel>
  // A secondary section is flat, like the page sections: the same header (icon, title, rule) and fields on the panel itself, one group split from the next by a hairline; only a tertiary one is a small card.
  const flat = level === 'secondary'
  return (
    <section id={id} role="group" aria-labelledby={headingId} className={cn('min-w-0', flat ? '[&:not(:first-child)]:border-t [&:not(:first-child)]:border-line [&:not(:first-child)]:pt-7' : cn(CARD_SURFACE[level], CARD_SPACING[level].body))}>
      <div className="grid gap-x-6 gap-y-4">
        <header className={cn('flex flex-col gap-1.5 border-b pb-3', flat ? 'border-line' : 'border-line-strong/50')}>
          <div className="flex items-center gap-2.5">
            <span className={cn('flex text-primary-600 dark:text-primary-300', '[&>svg]:size-5')} aria-hidden>{icon ?? defaultSectionIcon(title)}</span>
            <Heading id={headingId} className={flat ? 'font-sans text-base leading-6 font-semibold text-fg' : CARD_SPACING[level].title}>{title}</Heading>
            {actions && <span className="ml-auto flex items-center gap-2">{actions}</span>}
          </div>
          {description && <p className="text-sm text-fg-muted">{description}</p>}
        </header>
        <div className="flex min-w-0 flex-col gap-4">{children}</div>
      </div>
    </section>
  )
}
FormSection.displayName = 'FormSection'

/** Fields laid out in columns that collapse on a phone: three to a row on a large screen by default (four on an extra large one, 1152 px of grid and wider), four (`cols={4}`) for a group of four or eight short fields, two for a dialog. */
export function FormGrid({ cols = 3, compact = false, children }: { cols?: 1 | 2 | 3 | 4; compact?: boolean; children: ReactNode }) {
  // The columns follow the width of the grid's own box (a container query), so the same grid is right in a full-width form, beside a section title and in a dialog.
  const map = {
    1: 'grid-cols-1',
    2: 'grid-cols-1 @md:grid-cols-2',
    3: 'grid-cols-1 @md:grid-cols-2 @2xl:grid-cols-3 @6xl:grid-cols-4',
    4: 'grid-cols-1 @md:grid-cols-2 @2xl:grid-cols-3 @4xl:grid-cols-4',
  }
  // Labelled fields already reserve a line for feedback. In compact grids that line separates the rows.
  const spacing = compact ? 'gap-x-4 gap-y-0' : 'gap-x-5 gap-y-4'
  return <div className="@container"><div className={`grid ${spacing} ${map[cols]}`}>{children}</div></div>
}

/** A field that spans the full width of a `FormGrid` (`span="full"`, the default) or two of its columns (`span={2}` or `span={3}`, a long text field that sits beside short ones; one column on a phone, and `span={3}` is two columns on a medium width). */
export function FormSpan({ span = 'full', children }: { span?: 'full' | 2 | 3; children: ReactNode }) {
  return <div className={span === 3 ? '@md:col-span-2 @2xl:col-span-3' : span === 2 ? '@md:col-span-2' : 'col-span-full'}>{children}</div>
}

/**
 * Cancel / Save buttons. `bar` (the default, for a form page) is the Unified Directory action bar (a bar that follows the sections of a form is drawn by `Form` as the footer of the card, `footer`, inside the panel): the buttons centred (the status stays at the left edge, above the buttons on a phone), running to the edges of the page's
 * main card (it undoes the card's padding, so use it only as the last child of a form on a page), and sticky to the bottom of the window while the fields scroll. `inline` is the plain centred row for a dialog, a sign-in style page or a card inside a page.
 */
export function FormActions({ children, status, variant = 'bar', align = 'center' }: { children: ReactNode; /** Where the person stands (unsaved changes, saved): at the start of the bar, with the buttons at the end. Left out, a form that passes `dirty` to `Form` gets the shared `FormStatus`. */ status?: ReactNode; variant?: 'bar' | 'footer' | 'inline'; /** Where an `inline` row puts its buttons: `center` (the default since 2026-12-07, as page bars and dialog footers) or `end`. */ align?: 'end' | 'center' }) {
  // In the body of a dialog the row is the dialog's footer band (grey, ruled, edge to edge), as the Donor and EventGive dialogs; elsewhere it is the plain row.
  const inModal = useModalLayout()
  if (variant === 'inline') return <div className={cn('flex flex-wrap items-center gap-2', inModal ? MODAL_ACTION_BAND : align === 'center' ? 'justify-center' : 'justify-end')}>{inActionOrder(children)}</div>
  // The buttons of a page bar are the standard size (36 px) unless the page chose one.
  const large = (node: ReactNode): ReactNode => {
    if (!isValidElement<{ size?: string; children?: ReactNode }>(node)) return node
    // A button inside a `Show` (the Save button of a read-only page) gets the size too, so Save and Cancel are always the same height.
    if (node.type === Show) return cloneElement(node, undefined, Children.map(node.props.children, large))
    return node.props.size === undefined ? cloneElement(node, { size: 'md' }) : node
  }
  const buttons = inActionOrder(children).map(large)
  const shown = status ?? null
  // `footer` is the bar as the last part of the form's card (`Form` sets it): the same centred buttons, sticky to the bottom of the window while the card is on screen, with no negative margins.
  if (variant === 'footer') {
    return (
      <div className="sticky bottom-0 z-20 [@media(max-height:30rem)]:static flex flex-col items-center gap-2 bg-surface/95 px-3 py-2 backdrop-blur-md sm:flex-row sm:justify-center sm:px-4 dark:bg-surface-raised/95">
        {shown && <div className="min-w-0 sm:absolute sm:top-1/2 sm:left-4 sm:-translate-y-1/2">{shown}</div>}
        <div className="flex flex-wrap items-center justify-center gap-2">{buttons}</div>
      </div>
    )
  }
  return (
    <div className="sticky bottom-0 z-20 [@media(max-height:30rem)]:static -mx-3 -mb-3 flex flex-col items-center gap-2 border-t border-line bg-surface/95 px-3 py-2 shadow-[0_-4px_16px_rgb(var(--shadow-color)/0.05)] backdrop-blur-md sm:-mx-4 sm:flex-row sm:justify-center lg:-mx-4 dark:bg-surface-raised/95">
      {shown && <div className="min-w-0 sm:absolute sm:top-1/2 sm:left-4 sm:-translate-y-1/2 lg:left-4">{shown}</div>}
      <div className="flex flex-wrap items-center justify-center gap-2">{buttons}</div>
    </div>
  )
}
