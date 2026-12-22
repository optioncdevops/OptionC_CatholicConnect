import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

const LINK_CLASS = 'inline-flex min-h-8 items-center rounded-sm text-base font-medium text-primary-700 underline-offset-4 [overflow-wrap:anywhere] hover:underline dark:text-primary-300'

/** The look of a link kept to one line: cut with "..." when the box is too narrow (a long address); same size and row height as a normal link. */
const TRUNCATE_CLASS = 'block min-h-8 min-w-0 truncate rounded-sm text-base leading-8 font-medium text-primary-700 underline-offset-4 hover:underline dark:text-primary-300'

/** Where the link leads: an in-app route (`to`), or an outside address (`href`: a website, `mailto:` or `tel:`), which a website opens in a new tab. */
type TextLinkTarget = { to: string; href?: never } | { href: string; to?: never }

/** A link in running text or under a field ("Forgot Password?", a website address): brand colour, underlined on hover, with a comfortable hit area. */
export function TextLink({ id, to, href, truncate, children }: { id?: string; truncate?: boolean; children: ReactNode } & TextLinkTarget) {
  const linkClass = truncate ? TRUNCATE_CLASS : LINK_CLASS
  if (href !== undefined) {
    // Only a website, e-mail or phone address becomes a link; anything else (a `javascript:` or relative address from data) is shown as plain text.
    if (!/^(https?:\/\/|mailto:|tel:)/i.test(href)) return <span id={id} className={truncate ? 'block min-h-8 min-w-0 truncate text-base leading-8 text-fg' : 'text-base text-fg [overflow-wrap:anywhere]'}>{children}</span>
    const newTab = /^https?:\/\//i.test(href)
    return <a id={id} href={href} target={newTab ? '_blank' : undefined} rel={newTab ? 'noopener noreferrer' : undefined} className={linkClass}>{children}</a>
  }
  return <Link id={id} to={to} className={linkClass}>{children}</Link>
}
