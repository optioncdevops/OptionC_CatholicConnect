import type { ReactNode } from 'react'
import { ChevronRight } from 'lucide-react'
import { Link } from 'react-router-dom'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { toPascalCase } from '@app/utilities/valueConvert'
import { PAGE_HEADER_NOTE_SLOT_ID } from './pageHeaderSlot'

export interface Crumb {
  label: string
  to?: string
}

export interface PageHeaderProps {
  /** Id of the title (`txtPageTitle`). */
  id?: string
  title: string
  description?: string
  breadcrumbs?: Crumb[]
  /** The primary action (Add ...), on the right of the title row. */
  actions?: ReactNode
}

/**
 * The dark title band at the top of the page's main card (the card is drawn by `AppLayout`; the band runs to its edges through the negative
 * margins that undo the card's padding). Gold accent and serif title on the left, the actions and, on a form page, the required-field note on the right of the same row (the buttons inside
 * are recoloured by `.page-band` in `base.css`); breadcrumbs sit above the title and the description below it.
 */
export function PageHeader({ id, title, description, breadcrumbs, actions }: PageHeaderProps) {
  usePageTitle(title)
  return (
    <div className="page-band -mx-4 -mt-4 flex min-h-14 flex-col justify-center gap-1 rounded-t-2xl bg-primary-950 px-4 py-2.5 text-white sm:-mx-5 sm:-mt-5 sm:px-5">
      {breadcrumbs && breadcrumbs.length > 0 && (
        <nav aria-label="Breadcrumb">
          <ol className="flex flex-wrap items-center gap-1 text-xs text-primary-200">
            {breadcrumbs.map((crumb, index) => (
              <li key={crumb.label} className="flex items-center gap-1">
                {index > 0 && <ChevronRight className="size-3" aria-hidden />}
                {crumb.to ? <Link id={`lnkBreadcrumb${toPascalCase(crumb.label)}`} to={crumb.to} className="hover:text-white hover:underline">{crumb.label}</Link> : <span aria-current="page" className="text-white">{crumb.label}</span>}
              </li>
            ))}
          </ol>
        </nav>
      )}
      <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <div className="flex min-w-0 items-center gap-2.5">
          <span className="h-5 w-1 shrink-0 rounded-full bg-gold-400" aria-hidden />
          <h1 id={id} className="min-w-0 font-display text-xl leading-7 font-bold tracking-tight text-white">{title}</h1>
        </div>
        <div className="ml-auto flex shrink-0 flex-wrap items-center justify-end gap-x-4 gap-y-2">
          {actions && <div className="flex shrink-0 flex-wrap items-center gap-2">{actions}</div>}
          <div id={PAGE_HEADER_NOTE_SLOT_ID} className="empty:hidden" />
        </div>
      </div>
      {description && <p className="text-sm text-primary-200">{description}</p>}
    </div>
  )
}
