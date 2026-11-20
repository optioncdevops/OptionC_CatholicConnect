import type { ReactNode } from 'react'
import { ChevronRight, Eye } from '@app/components/icons/fontAwesome'
import { Link, useLocation } from 'react-router-dom'
import { appConfig } from '@app/config/app.config'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Button } from '../ui/Button'
import { PAGE_HEADER_NOTE_SLOT_ID } from './pageHeaderSlot'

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
  /** One short line under the title that says what the page is for. */
  description?: string
  breadcrumbs?: Crumb[]
  /** The primary action (Add ...), on the right of the title row. */
  actions?: ReactNode
}

/**
 * The heading of a page: charcoal title (24 px semibold) with a short gold rule under it, an optional one-line description, breadcrumbs above, and the
 * page actions and, on a form page, the required-field note on the right of the same row. A soft lavender wash fades out behind it (it runs under the top bar
 * through negative margins that undo the page padding) with a faint three-arch window line drawing in the free space between the title and the actions on a wide screen (it is a flex cell of its own, so it never sits behind an action button). On paper only the title
 * and description print.
 */
export function PageHeader({ id, title, description, breadcrumbs, actions }: PageHeaderProps) {
  usePageTitle(title)
  const location = useLocation()
  const preview = appConfig.pagePreview?.(location) ?? null
  return (
    <header className="relative -mx-4 -mt-6 overflow-hidden px-4 pt-6 pb-1 sm:-mx-6 sm:px-6 lg:-mx-8 lg:px-8 print:m-0 print:border-b-2 print:border-black print:p-0 print:pb-2">
      <div className="pointer-events-none absolute inset-0 bg-gradient-to-b from-primary-50 to-transparent print:hidden dark:from-primary-950/50" aria-hidden />
      <div className="relative flex flex-col gap-1">
        {breadcrumbs && breadcrumbs.length > 0 && (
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
        )}
        <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-3">
          <div className="min-w-0">
            <h1 id={id} className="font-heading text-2xl leading-8 font-semibold tracking-tight text-fg print:text-black">{title}</h1>
            <span className="mt-1.5 block h-0.5 w-9 rounded-full bg-gold-400 print:hidden" aria-hidden />
            {description && <p className="mt-2 text-sm text-fg-muted print:text-black">{description}</p>}
          </div>
          <div className="pointer-events-none relative hidden min-w-0 flex-1 self-stretch overflow-hidden lg:block print:hidden" aria-hidden>
            <svg className="absolute inset-y-0 right-0 h-full w-60 text-primary-700 opacity-[0.05] dark:text-primary-300" viewBox="0 0 240 96" preserveAspectRatio="xMaxYMin slice" aria-hidden>
              <g fill="none" stroke="currentColor" strokeWidth="1.4">
                <path d="M20 96V52a28 28 0 0 1 56 0v44" />
                <path d="M92 96V34a36 36 0 0 1 72 0v62" />
                <path d="M104 96V38a24 24 0 0 1 48 0v58" />
                <path d="M180 96V52a28 28 0 0 1 56 0v44" />
                <circle cx="128" cy="20" r="6" />
              </g>
            </svg>
          </div>
          <div className="ml-auto flex shrink-0 flex-wrap items-center justify-end gap-x-4 gap-y-2 print:hidden">
            {(preview || actions) && (
              <div className="flex shrink-0 flex-wrap items-center gap-2">
                {preview && (
                  <Button id="btnPagePreview" variant="outline" startIcon={<Eye aria-hidden />} onClick={() => { window.open(preview.href, '_blank', 'noopener,noreferrer') }}>{preview.label}</Button>
                )}
                {actions}
              </div>
            )}
            <div id={PAGE_HEADER_NOTE_SLOT_ID} className="empty:hidden" />
          </div>
        </div>
      </div>
    </header>
  )
}
