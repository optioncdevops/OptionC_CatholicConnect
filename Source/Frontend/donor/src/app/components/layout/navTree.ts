import type { MenuEntry } from '@app/types/session'

/** A link of the sidebar. `icon` is an icon name (a link inside a group shows it too, at a smaller size). */
export interface NavLinkNode {
  type: 'link'
  key: string
  label: string
  to: string
  icon: string | null
}

/** A group of links under one title (a menu entry without a route of its own). */
export interface NavGroupNode {
  type: 'group'
  key: string
  label: string
  icon: string | null
  children: NavLinkNode[]
}

/** A section label between groups of entries. */
export interface NavHeaderNode {
  type: 'header'
  key: string
  label: string
}

export type NavNode = NavLinkNode | NavGroupNode | NavHeaderNode

/** Where an app shows its menu (`appConfig.navLayout`): a sidebar on the left, or a bar of section dropdowns under the top bar. */
export type NavLayout = 'side' | 'top'

/** True when the menu is the top bar (`appConfig.navLayout` 'top'). A function, so an app whose setting is the literal 'side' still compiles. */
export const isTopNav = (layout: NavLayout): boolean => layout === 'top'

/** A section of the top bar: its header and every link under it (the children of its groups included). `label` is empty for the links before the first header. */
export interface NavSection {
  key: string
  label: string
  links: NavLinkNode[]
}

const toLink = (entry: MenuEntry): NavLinkNode => ({ type: 'link', key: `f${entry.featureId}`, label: entry.title, to: entry.routePath ?? '/', icon: entry.icon })

/**
 * Turns the menu the API sends (flat, ordered by `sortOrder`) into the sidebar tree: section headers, top links, and groups with their
 * children. A group without a child the role may use, and a header with nothing under it, are left out; a group with exactly one such
 * child is shown as that child's link (a folder only when it holds two or more pages).
 */
export function buildNav(menu: MenuEntry[]): NavNode[] {
  const sorted = [...menu].sort((a, b) => a.sortOrder - b.sortOrder || a.featureId - b.featureId)
  const nodes: NavNode[] = []
  for (const entry of sorted) {
    if (entry.kind === 0) nodes.push({ type: 'header', key: `f${entry.featureId}`, label: entry.title })
    else if (entry.kind === 1 && entry.routePath) nodes.push(toLink(entry))
    else if (entry.kind === 1) {
      const children = sorted.filter((child) => child.kind === 2 && child.parentId === entry.featureId && child.routePath).map(toLink)
      const [only] = children
      // One usable child: the menu shows that page directly (with the group's icon when the page has none); two or more: a folder.
      if (children.length === 1 && only) nodes.push({ ...only, icon: only.icon ?? entry.icon })
      else if (children.length > 1) nodes.push({ type: 'group', key: `f${entry.featureId}`, label: entry.title, icon: entry.icon, children })
    }
  }
  return nodes.filter((node, index) => node.type !== 'header' || (index + 1 < nodes.length && nodes[index + 1]?.type !== 'header'))
}

/** Groups the sidebar tree by its section headers for the top bar; the links before the first header form a section without a label. */
export function buildSections(nodes: NavNode[]): NavSection[] {
  const sections: NavSection[] = []
  for (const node of nodes) {
    if (node.type === 'header') {
      sections.push({ key: node.key, label: node.label, links: [] })
      continue
    }
    if (sections.length === 0) sections.push({ key: 'top', label: '', links: [] })
    sections.at(-1)?.links.push(...(node.type === 'group' ? node.children : [node]))
  }
  return sections.filter((section) => section.links.length > 0)
}
