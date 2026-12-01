import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useSession } from '@app/stores/sessionStore'
import { firstPageOf, isPathAllowed } from '../utils/portalShellUtils'
import { AccessDenied } from './AccessDenied'

/**
 * The prototype's route guard: a person without a chosen seminary goes to Choose Seminary, a seminarian opening `/` goes to his first page, and a page the
 * menu does not open shows Access Denied. The real API checks the same rights again on every call.
 */
export function MenuGuard() {
  //#region Hooks
  const user = useSession((state) => state.user)
  const menu = useSession((state) => state.menu)
  const { pathname } = useLocation()
  //#endregion

  //#region Render
  if (!user?.dioceseId) return <Navigate to="/choose-seminary" replace />
  if (pathname === '/' && !menu.some((entry) => entry.routePath === '/')) return <Navigate to={firstPageOf(menu)} replace />
  return isPathAllowed(pathname, menu) ? <Outlet /> : <AccessDenied />
  //#endregion
}
