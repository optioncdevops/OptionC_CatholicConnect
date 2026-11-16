import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { appConfig } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'

/** Sends a visitor without a participant session to the sign-in page and brings them back (with the page's own state) after. */
export function RequireAuth() {
  const token = useSession((s) => s.token)
  const location = useLocation()
  return token ? <Outlet /> : <Navigate to={appConfig.signInPath} replace state={{ from: location.pathname, fromState: location.state as unknown }} />
}
