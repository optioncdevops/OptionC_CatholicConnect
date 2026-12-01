import type { RouteObject } from 'react-router-dom'

/** The tree screens (inside the layout): Invited Tree View (`/invited-tree`, Donor, menu 314) and Giving Tree (`/giving-tree`, Admin, menu 221). */
export const treeRoutes: RouteObject[] = [
  { path: 'invited-tree', lazy: async () => ({ Component: (await import('../pages/InvitedTreePage')).default }) },
  { path: 'giving-tree', lazy: async () => ({ Component: (await import('../pages/GivingTreePage')).default }) },
]
