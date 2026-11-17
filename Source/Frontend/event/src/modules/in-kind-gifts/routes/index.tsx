import type { RouteObject } from 'react-router-dom'

/**
 * The In-Kind Gifts screen (feature 14, menu path `/in-kind-gifts`): the items of one event (`/in-kind-gifts?eventId=12`, or the event picker); the
 * item dialogs and the Gifts dialog of an item open on the list, so there is no separate form route.
 */
export const inKindGiftRoutes: RouteObject[] = [
  { path: 'in-kind-gifts', lazy: async () => ({ Component: (await import('../pages/InKindGiftListPage')).default }) },
]
