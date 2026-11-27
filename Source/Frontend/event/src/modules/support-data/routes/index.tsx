import type { RouteObject } from 'react-router-dom'
import { SUPPORT_NODES } from '../utils/supportDataUtils'

/**
 * The support data screens (menu "Locations" to "Budget Categories", "Countries", "States"): the nine editable lists share one lazy page that is given
 * its node; the countries and states are two read-only pages. Paths are the menu `RoutePath` values without the leading slash.
 */
export const supportDataRoutes: RouteObject[] = [
  ...SUPPORT_NODES.map((node): RouteObject => ({
    path: node.routePath.slice(1),
    lazy: async () => {
      const Page = (await import('../pages/SupportDataListPage')).default
      return { element: <Page node={node} /> }
    },
  })),
  { path: 'countries', lazy: async () => ({ Component: (await import('../pages/CountryListPage')).default }) },
  { path: 'states', lazy: async () => ({ Component: (await import('../pages/StateListPage')).default }) },
]
