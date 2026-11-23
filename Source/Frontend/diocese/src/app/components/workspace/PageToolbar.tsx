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
  /** Right side: the primary action. */
  actions?: ReactNode
}

/**
 * The page title row on a soft lavender wash that fades out downward and runs to the edges of the page (it undoes the page padding through negative margins): a small
 * mark, a quiet caption, the title in the interface font and the primary action at the right. No banner, no artwork.
 */
export function PageToolbar({ id, caption, title, icon, actions }: PageToolbarProps) {
  return (
    <header className="-mx-4 -mt-6 flex flex-wrap items-center justify-between gap-x-6 gap-y-3 bg-gradient-to-b from-primary-50 via-primary-50/40 to-transparent px-4 pt-6 pb-5 sm:-mx-6 sm:px-6 lg:-mx-8 lg:px-8 dark:from-primary-950/40 dark:via-primary-950/10">
      <div className="flex min-w-0 items-center gap-3.5">
        {icon && <span className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-primary-500 to-primary-700 text-white shadow-card" aria-hidden>{icon}</span>}
        <div className="min-w-0">
          {caption && <p className="text-sm text-fg-muted">{caption}</p>}
          <h1 id={id} className="font-sans text-2xl leading-8 font-semibold tracking-tight text-fg [overflow-wrap:anywhere] sm:text-3xl sm:leading-9">{title}</h1>
        </div>
      </div>
      {actions && <div className="flex shrink-0 flex-wrap items-center gap-2 print:hidden">{actions}</div>}
    </header>
  )
}
