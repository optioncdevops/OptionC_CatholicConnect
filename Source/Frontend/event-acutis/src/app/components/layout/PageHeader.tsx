import type { ReactNode } from 'react'
import { ChevronRight } from 'lucide-react'
import { Link } from 'react-router-dom'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { toPascalCase } from '@app/utilities/valueConvert'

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

/** The page title with the actions on the right of the same row; breadcrumbs sit above it and the description below. */
export function PageHeader({ id, title, description, breadcrumbs, actions }: PageHeaderProps) {
  usePageTitle(title)
  return (
    <div className="space-y-1">
      {breadcrumbs && breadcrumbs.length > 0 && (
        <nav aria-label="Breadcrumb">
          <ol className="flex flex-wrap items-center gap-1 text-xs text-fg-muted">
            {breadcrumbs.map((crumb, index) => (
              <li key={crumb.label} className="flex items-center gap-1">
                {index > 0 && <ChevronRight className="size-3" aria-hidden />}
                {crumb.to ? <Link id={`lnkBreadcrumb${toPascalCase(crumb.label)}`} to={crumb.to} className="hover:text-primary-600 hover:underline">{crumb.label}</Link> : <span aria-current="page" className="text-fg">{crumb.label}</span>}
              </li>
            ))}
          </ol>
        </nav>
      )}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 id={id} className="min-w-0 text-2xl font-bold tracking-tight text-fg">{title}</h1>
        {actions && <div className="flex shrink-0 flex-wrap items-center gap-2">{actions}</div>}
      </div>
      {description && <p className="text-sm text-fg-muted">{description}</p>}
    </div>
  )
}
