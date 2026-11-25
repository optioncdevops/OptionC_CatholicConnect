import type { RouteObject } from 'react-router-dom'
import { CONGREGATION_KINDS } from '../utils/congregationUtils'

const list = async () => ({ Component: (await import('../pages/CongregationListPage')).default })
const form = async () => ({ Component: (await import('../pages/CongregationFormPage')).default })
const detail = async () => ({ Component: (await import('../pages/CongregationDetailPage')).default })
const member = async () => ({ Component: (await import('../pages/CongregationMemberPage')).default })

/**
 * The Religious Men Congregations (menu 71) and Religious Women Congregations (menu 72) screens of the group Religious Congregations (70): per type the list (tabs Congregations
 * and My Requests), the edit form of a presence and the Congregation Details page (both with the presence id in `location.state`), and the Member Details page (the member id
 * in `location.state`). The two menus share the pages; the route says
 * which type it is.
 */
export const congregationRoutes: RouteObject[] = CONGREGATION_KINDS.flatMap((kind) => [
  { path: kind.path.slice(1), lazy: list },
  { path: kind.editPath.slice(1), lazy: form },
  { path: kind.detailPath.slice(1), lazy: detail },
  { path: kind.memberPath.slice(1), lazy: member },
])
