/**
 * Extra pages that keep a menu link highlighted: the key is the route of a menu link (`/events`), the value the routes of pages that belong
 * to it but have no menu entry of their own (`/edit-event`, `/checklist`). A page matches an entry when its path is the entry or lies under it.
 * Each app lists its own pages in `NAV_ACTIVE_FOR` (`nav.ts`); the shared layout holds no route of any app.
 */
export type NavActiveFor = Readonly<Record<string, readonly string[]>>

/** True when `pathname` is `base` or lies under it (the root only matches itself). */
const isUnder = (pathname: string, base: string) => (base === '/' ? pathname === '/' : pathname === base || pathname.startsWith(`${base}/`))

/** The first path segment (`/edit-event/12` gives `edit-event`). */
const firstSegment = (path: string) => path.split('/').find((part) => part !== '') ?? ''

/** The verbs routes put in front of the feature name (rule F-22: `/add-{feature}`, `/edit-{feature}`). */
const ACTION_PREFIXES = ['add-', 'edit-', 'view-', 'new-']

/** `edit-speaker` gives `speaker`; a segment without a verb is returned as it is. */
const featureOf = (segment: string) => {
  const prefix = ACTION_PREFIXES.find((verb) => segment.startsWith(verb))
  return prefix ? segment.slice(prefix.length) : segment
}

/** The plural spellings of a feature name: `speaker` is `speakers`, `country` is `countries`, `address` is `addresses`. */
const pluralsOf = (feature: string) => [`${feature}s`, `${feature}es`, ...(feature.endsWith('y') ? [`${feature.slice(0, -1)}ies`] : [])]

/** The longest of `candidates`, so the most specific entry wins. */
const longest = (candidates: readonly string[]) => candidates.reduce<string | undefined>((best, item) => (best === undefined || item.length > best.length ? item : best), undefined)

/**
 * The one menu link to highlight for `pathname`, or `undefined` when none fits. In this order: (1) the link whose route is the page or the
 * longest one above it, so a parent and a child link are never both lit; (2) a link that lists the page in `activeFor`; (3) the link of the
 * same feature by name (`/edit-speaker` lights `/speakers`, `/dioceses-users` lights `/dioceses`).
 */
export function findActiveNavPath(pathname: string, links: readonly string[], activeFor: NavActiveFor = {}): string | undefined {
  const direct = longest(links.filter((to) => isUnder(pathname, to)))
  if (direct) return direct

  const registered = links
    .map((to) => ({ to, alias: longest((activeFor[to] ?? []).filter((alias) => isUnder(pathname, alias))) }))
    .filter((match): match is { to: string; alias: string } => match.alias !== undefined)
    .sort((a, b) => b.alias.length - a.alias.length)[0]
  if (registered) return registered.to

  const segment = firstSegment(pathname)
  if (segment === '') return undefined
  const feature = featureOf(segment)
  const named = links.filter((to) => {
    const linkSegment = firstSegment(to)
    if (linkSegment === '') return false
    return linkSegment === feature || pluralsOf(feature).includes(linkSegment) || segment.startsWith(`${linkSegment}-`)
  })
  return longest(named)
}
