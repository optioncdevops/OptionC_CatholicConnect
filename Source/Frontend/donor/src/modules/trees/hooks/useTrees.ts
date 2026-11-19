import { useQuery } from '@tanstack/react-query'
import { treeService } from '../services/treeService'
import type { TreeKind } from '../types/Tree.types'

/** Query keys of the tree screens. */
export const treeKeys = {
  events: (kind: TreeKind) => ['trees', kind, 'events'] as const,
  tree: (kind: TreeKind, eventId: number) => ['trees', kind, 'tree', eventId] as const,
}

/** The event picker of a tree. */
export const useTreeEvents = (kind: TreeKind) =>
  useQuery({ queryKey: treeKeys.events(kind), queryFn: () => treeService.events(kind), select: (result) => result.data })

/** The tree of the chosen event; idle until an event is chosen. */
export const useEventTree = (kind: TreeKind, eventId: number | undefined) =>
  useQuery({ queryKey: treeKeys.tree(kind, eventId ?? 0), queryFn: () => treeService.tree(kind, eventId ?? 0), select: (result) => result.data, enabled: Boolean(eventId) })
