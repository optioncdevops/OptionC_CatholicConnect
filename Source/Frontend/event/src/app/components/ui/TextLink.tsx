import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

const LINK_CLASS = 'inline-flex min-h-8 items-center rounded-sm text-base font-medium text-primary-700 underline-offset-4 [overflow-wrap:anywhere] hover:underline dark:text-primary-300'

/** Where the link leads: an in-app route (`to`), or an outside address (`href`: a website, `mailto:` or `tel:`), which a website opens in a new tab. */
type TextLinkTarget = { to: string; href?: never } | { href: string; to?: never }

/** A link in running text or under a field ("Forgot Password?", a website address): brand colour, underlined on hover, with a comfortable hit area. */
export function TextLink({ id, to, href, state, children }: { id?: string; children: ReactNode; /** The router state an in-app link carries (where the next page returns to). */ state?: unknown } & TextLinkTarget) {
  if (href !== undefined) {
    // Only a website, e-mail or phone address becomes a link; anything else (a `javascript:` or relative address from data) is shown as plain text.
    if (!/^(https?:\/\/|mailto:|tel:)/i.test(href)) return <span id={id} className="text-base text-fg [overflow-wrap:anywhere]">{children}</span>
    const newTab = /^https?:\/\//i.test(href)
    return <a id={id} href={href} target={newTab ? '_blank' : undefined} rel={newTab ? 'noopener noreferrer' : undefined} className={LINK_CLASS}>{children}</a>
  }
  return <Link id={id} to={to} state={state} className={LINK_CLASS}>{children}</Link>
}
