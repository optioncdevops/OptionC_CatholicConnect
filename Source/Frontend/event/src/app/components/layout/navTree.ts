import type { MenuEntry } from '@app/types/session'

/** A link of the sidebar. `icon` is a lucide icon name (top level only). */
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

const toLink = (entry: MenuEntry): NavLinkNode => ({ type: 'link', key: `f${entry.featureId}`, label: entry.title, to: entry.routePath ?? '/', icon: entry.icon })

/**
 * Turns the menu the API sends (flat, ordered by `sortOrder`) into the sidebar tree: section headers, top links, and groups with their
 * children. A group without a child the role may use, and a header with nothing under it, are left out.
 */
export function buildNav(menu: MenuEntry[]): NavNode[] {
  const sorted = [...menu].sort((a, b) => a.sortOrder - b.sortOrder || a.featureId - b.featureId)
  const nodes: NavNode[] = []
  for (const entry of sorted) {
    if (entry.kind === 0) nodes.push({ type: 'header', key: `f${entry.featureId}`, label: entry.title })
    else if (entry.kind === 1 && entry.routePath) nodes.push(toLink(entry))
    else if (entry.kind === 1) {
      const children = sorted.filter((child) => child.kind === 2 && child.parentId === entry.featureId && child.routePath).map(toLink)
      if (children.length > 0) nodes.push({ type: 'group', key: `f${entry.featureId}`, label: entry.title, icon: entry.icon, children })
    }
  }
  return nodes.filter((node, index) => node.type !== 'header' || (index + 1 < nodes.length && nodes[index + 1]?.type !== 'header'))
}
