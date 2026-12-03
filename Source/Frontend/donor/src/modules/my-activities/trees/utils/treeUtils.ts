import type { TreeViewItem } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import type { Option } from '@app/components/formControls'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { TreeBranch, TreeEvent, TreeNode } from '../types/Tree.types'

/** The tree screens: the donor's Invited Tree View (menu 314) and the Admin's Giving Tree (menu 221). */
export const TREE_PATHS = Object.freeze({ invited: '/invited-tree', giving: '/giving-tree' } as const)

/** The events of a picker as options (the id as text). */
export const treeEventOptions = (events: readonly TreeEvent[]): Option[] => events.map((event) => ({ value: idToText(event.eventId), label: event.eventName }))

/** Nests the flat rows of the API by `parentId` (a root has 0, or a parent that is not in the list), keeping the order the API sent. */
export const buildTree = (nodes: readonly TreeNode[]): TreeBranch[] => {
  const branches = new Map<number, TreeBranch>(nodes.map((node) => [node.nodeId, { node, children: [] }]))
  const roots: TreeBranch[] = []
  for (const node of nodes) {
    const branch = branches.get(node.nodeId)
    if (!branch) continue
    const parent = node.parentId === 0 ? undefined : branches.get(node.parentId)
    if (parent && parent !== branch) parent.children.push(branch)
    else roots.push(branch)
  }
  return roots
}

/** The event chosen in the picker as an id, or `undefined` while none is chosen. */
export const chosenEventId = (text: string): number | undefined => toPositiveInt(text)

/** The figures above a tree: everyone in it, those who gave, and how many levels deep it goes. */
export interface TreeSummary {
  people: number
  givers: number
  levels: number
}

/** Counts the people of a tree, those with an amount above 0, and its depth in levels (a lone root is 1). */
export const treeSummary = (branches: readonly TreeBranch[]): TreeSummary => {
  const walk = (list: readonly TreeBranch[], level: number): TreeSummary => list.reduce<TreeSummary>((sum, branch) => {
    const below = walk(branch.children, level + 1)
    return { people: sum.people + 1 + below.people, givers: sum.givers + (branch.node.amount > 0 ? 1 : 0) + below.givers, levels: Math.max(sum.levels, level, below.levels) }
  }, { people: 0, givers: 0, levels: 0 })
  return walk(branches, 1)
}

/** The total a person and everyone below him gave. */
const teamTotal = (branch: TreeBranch): number => branch.children.reduce((sum, child) => sum + teamTotal(child), branch.node.amount)

/** The branches as cards of the shared `TreeView`: the name, "{n} Invited · Team {total}" when he invited someone, and his own amount (green when he gave). */
export const toTreeViewItems = (branches: readonly TreeBranch[]): TreeViewItem[] => branches.map((branch) => ({
  id: idToText(branch.node.nodeId),
  title: branch.node.name || '-',
  subtitle: branch.children.length > 0 ? `${String(branch.children.length)} Invited · Team ${formatMoney(teamTotal(branch))}` : undefined,
  value: formatMoney(branch.node.amount),
  valueTone: branch.node.amount > 0 ? 'success' : 'muted',
  children: toTreeViewItems(branch.children),
}))
