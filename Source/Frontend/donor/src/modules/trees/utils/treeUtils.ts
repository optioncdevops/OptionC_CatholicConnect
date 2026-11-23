import type { Option } from '@app/components/form'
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
