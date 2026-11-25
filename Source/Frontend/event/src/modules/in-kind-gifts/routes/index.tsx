import type { RouteObject } from 'react-router-dom'

/**
 * The In-Kind Gifts screen (feature 14, menu path `/in-kind-gifts`) has no route of its own: its items are the In-Kind Gifts section of the Money page
 * (`/in-kind-gifts` is a route of the Donations module, `InKindPanel`); the item dialogs and the Gifts dialog of an item open on that page.
 */
export const inKindGiftRoutes: RouteObject[] = []
