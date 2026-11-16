import type { RouteObject } from 'react-router-dom'
import { MINISTRY_GROUP_PATHS } from '../utils/ministryGroupUtils'

const list = async () => ({ Component: (await import('../pages/MinistryGroupListPage')).default })
const detail = async () => ({ Component: (await import('../pages/MinistryGroupDetailPage')).default })

/** The Groups screens (menu "Groups" 39): the groups of the signed-in user (`/ministry-groups`, also the menu route that carries the feature right) and the details of one (`/view-ministry-group`, the id in `location.state`). */
export const ministryGroupRoutes: RouteObject[] = [
  { path: MINISTRY_GROUP_PATHS.list.slice(1), lazy: list },
  { path: MINISTRY_GROUP_PATHS.view.slice(1), lazy: detail },
]
