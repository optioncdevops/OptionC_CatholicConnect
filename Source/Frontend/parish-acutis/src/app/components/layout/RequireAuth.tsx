import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useSession } from '@app/stores/sessionStore'

/** Sends a visitor without a session to the sign-in page and brings them back after; not after a Sign Out, where the next user starts at the dashboard. */
export function RequireAuth() {
  const token = useSession((s) => s.token)
  const signedOut = useSession((s) => s.signedOut)
  const location = useLocation()
  return token ? <Outlet /> : <Navigate to="/login" replace state={signedOut ? undefined : { from: location.pathname }} />
}
