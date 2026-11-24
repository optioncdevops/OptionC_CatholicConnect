import type { ReactNode } from 'react'

export interface PageToolbarProps {
  /** Id of the title (`txtPageTitle`). */
  id?: string
  /** One quiet line above the title (the date). */
  caption?: string
  /** The organisation or page name. */
  title: string
  /** A small glyph in the mark at the left of the title. */
  icon?: ReactNode
  /** One short line under the title (what the page shows). */
  description?: string
  /** Right side: the primary action. */
  actions?: ReactNode
}

/**
 * The page title row on a light grey wash that runs to the edges of the page (it undoes the page padding through negative margins): a mark,
 * a small uppercase caption, the title, one short description line and the primary action at the right, closed by a hairline. No banner, no artwork.
 */
export function PageToolbar({ id, caption, title, icon, description, actions }: PageToolbarProps) {
  return (
    <header className="-mx-3 -mt-3 flex flex-wrap items-center justify-between gap-x-6 gap-y-4 border-b border-line/60 bg-line-strong/30 px-3 pt-3 pb-3 sm:-mx-4 sm:px-4 lg:-mx-4 lg:px-4 dark:bg-surface-raised">
      <div className="flex min-w-0 items-center gap-4">
        {icon && <span className="flex size-14 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-primary-500 to-primary-700 text-xl text-white shadow-card ring-4 ring-primary-100/70 dark:ring-primary-900/40" aria-hidden>{icon}</span>}
        <div className="min-w-0">
          {caption && <p className="text-xs font-semibold tracking-wider text-fg-muted uppercase">{caption}</p>}
          <h1 id={id} className="font-sans text-[1.625rem] leading-8 font-semibold! tracking-tight text-fg [overflow-wrap:anywhere] sm:text-[1.75rem] sm:leading-9">{title}</h1>
          {description && <p className="mt-0.5 text-sm text-fg-muted">{description}</p>}
        </div>
      </div>
      {actions && <div className="flex shrink-0 flex-wrap items-center gap-2 print:hidden">{actions}</div>}
    </header>
  )
}
