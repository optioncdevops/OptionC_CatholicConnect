import { useSyncExternalStore, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { ChevronRight, Eye } from '@app/components/icons/fontAwesome'
import { Link, useLocation } from 'react-router-dom'
import { appConfig } from '@app/config/app.config'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Button } from '../ui/Button'
import { PAGE_HEADER_NOTE_SLOT_ID, pageTitleSlot } from './pageHeaderSlot'

export interface Crumb {
  label: string
  to?: string
}

/** Where a page's Preview button leads: a full address, opened in a new tab. */
export interface PagePreviewLink {
  label: string
  href: string
}

/** The app's rule for the Preview button: from the address and router state of the current page, the link to show, or null for a page with nothing to preview. */
export type PagePreviewResolver = (location: { pathname: string; search: string; state: unknown }) => PagePreviewLink | null

export interface PageHeaderProps {
  /** Id of the title (`txtPageTitle`). */
  id?: string
  title: string
  /** Accepted for compatibility and not shown: the title says what the page is. */
  description?: string
  breadcrumbs?: Crumb[]
  /** A quiet line beside the title (the date and the liturgical day of Prayer & Faith Life). */
  meta?: string
  /** The primary action (Add ...), on the right of the title row. */
  actions?: ReactNode
}

/**
 * The heading of a page as a slim title card: the title (no icon in front of it, the EventGive / Donor look of 2026-12-04) and, on the right
 * of the same row, the page actions and (on a form page) the required-field note. Only the title is shown, no label or description, to save the height; breadcrumbs sit above the card.
 * On paper only the title prints.
 */
export function PageHeader({ id, title, meta, breadcrumbs, actions }: PageHeaderProps) {
  usePageTitle(title)
  const location = useLocation()
  const preview = appConfig.pagePreview?.(location) ?? null
  const slot = useSyncExternalStore(pageTitleSlot.subscribe, pageTitleSlot.get)
  const crumbs = breadcrumbs && breadcrumbs.length > 0 ? (
    <nav aria-label="Breadcrumb" className="print:hidden">
      <ol className="flex flex-wrap items-center gap-1 text-sm text-fg-muted">
        {breadcrumbs.map((crumb, index) => (
          <li key={crumb.label} className="flex items-center gap-1">
            {index > 0 && <ChevronRight className="size-3.5" aria-hidden />}
            {crumb.to ? <Link id={`lnkBreadcrumb${toPascalCase(crumb.label)}`} to={crumb.to} className="rounded-sm hover:text-primary-700 hover:underline dark:hover:text-primary-300">{crumb.label}</Link> : <span aria-current="page" className="text-fg">{crumb.label}</span>}
          </li>
        ))}
      </ol>
    </nav>
  ) : null
  const band = (
    <div className={slot ? 'relative flex flex-wrap items-center justify-between gap-x-4 gap-y-2 bg-line-strong/30 px-3 py-1.5 sm:px-4 dark:bg-surface-raised dark:bg-none print:p-0' : 'relative flex flex-wrap items-center justify-between gap-x-4 gap-y-2 py-1 print:p-0'}>
      <div className="relative flex min-w-0 items-center gap-3">
        <div className="min-w-0">
          <h1 id={id} className="font-sans text-lg leading-7 font-semibold tracking-tight text-fg [overflow-wrap:anywhere] sm:text-[1.25rem] print:text-black">{title}</h1>
          {meta ? <p className="text-sm text-fg-muted sm:hidden">{meta}</p> : null}
        </div>
        {meta ? <span className="hidden text-[0.9375rem] text-fg-muted sm:inline">{meta}</span> : null}
      </div>
      <div className="relative ml-auto flex max-w-full min-w-0 flex-wrap items-center justify-end gap-x-4 gap-y-2 print:hidden">
        {(preview || actions) && (
          <div className="flex max-w-full min-w-0 flex-wrap items-center gap-2">
            {preview && (
              <Button id="btnPagePreview" variant="outline" startIcon={<Eye aria-hidden />} onClick={() => { window.open(preview.href, '_blank', 'noopener,noreferrer') }}>{preview.label}</Button>
            )}
            {actions}
          </div>
        )}
        <div id={PAGE_HEADER_NOTE_SLOT_ID} className="empty:hidden" />
      </div>
    </div>
  )
  return (
    <>
      {slot && !crumbs ? null : (
        <header className="flex flex-col gap-2 print:border-b-2 print:border-black print:pb-2">
          {crumbs}
          {slot ? null : band}
        </header>
      )}
      {slot ? createPortal(band, slot) : null}
    </>
  )
}
