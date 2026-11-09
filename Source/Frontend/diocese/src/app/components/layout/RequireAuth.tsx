import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useSession } from '@app/stores/sessionStore'

/** Sends a visitor without a session to the sign-in page and brings them back after. */
export function RequireAuth() {
  const token = useSession((s) => s.token)
  const location = useLocation()
  return token ? <Outlet /> : <Navigate to="/login" replace state={{ from: location.pathname }} />
}
