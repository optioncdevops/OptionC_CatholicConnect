import type { ReactNode } from 'react'

export interface ResourceLinkProps {
  id?: string
  title: string
  description?: string
  /** The outside address; it opens in a new tab. Only an http or https address becomes a link: any other (a `javascript:` or relative address from data) leaves the card as plain text. Not used with `onOpen`. */
  href?: string
  /** A resource with a file: the card is a button that opens the file in a window instead of a link. */
  onOpen?: () => void
  /** A small icon on a violet tile. */
  icon?: ReactNode
}

/** A link card to an outside Catholic resource: a violet icon tile, the title with an arrow, and one line of description. */
export function ResourceLink({ id, title, description, href, onOpen, icon }: ResourceLinkProps) {
  const className = 'flex items-start gap-3 rounded-xl border border-line p-3.5 text-left text-fg no-underline hover:border-primary-300 hover:bg-surface-muted focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring dark:hover:border-primary-600'
  const body = (
    <>
      {icon ? <span className="grid size-10 flex-none place-items-center rounded-[0.625rem] bg-primary-50 text-primary-700 dark:bg-primary-500/15 dark:text-primary-300 [&>svg]:size-5" aria-hidden>{icon}</span> : null}
      <span>
        <b className="block text-[0.9375rem] leading-snug">{title} ↗</b>
        {description ? <span className="text-sm text-fg-muted">{description}</span> : null}
      </span>
    </>
  )
  return onOpen ? (
    <button id={id} type="button" onClick={onOpen} className={className}>{body}</button>
  ) : !href || !/^https?:\/\//i.test(href) ? (
    <div id={id} className={className}>{body}</div>
  ) : (
    <a id={id} href={href} target="_blank" rel="noopener noreferrer" className={className}>{body}</a>
  )
}
