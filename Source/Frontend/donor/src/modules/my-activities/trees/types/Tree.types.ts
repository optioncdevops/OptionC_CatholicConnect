/** An event of a tree picker (`EventTree/GetInvitedEvents`, `EventTree/GetGivingTreeEvents`). */
export interface TreeEvent {
  eventId: number
  eventName: string
  startDate: string | null
}

/** One person of a tree, as the API sends it: flat, a parent before its children. */
export interface TreeNode {
  nodeId: number
  /** The parent person, 0 for a root. */
  parentId: number
  name: string
  depth: number
  /** The person's counted donations to the event. */
  amount: number
}

/** The tree of an event (`EventTree/GetInvitedTree`, `EventTree/GetGivingTree`). */
export interface EventTree {
  eventId: number
  eventName: string
  /** The event total. */
  raisedAmount: number
  nodes: TreeNode[]
}

/** A person with the people below him, as the page draws it. */
export interface TreeBranch {
  node: TreeNode
  children: TreeBranch[]
}

/** Which tree a page shows: the donor's Invited Tree or the Admin's Giving Tree. */
export type TreeKind = 'invited' | 'giving'
