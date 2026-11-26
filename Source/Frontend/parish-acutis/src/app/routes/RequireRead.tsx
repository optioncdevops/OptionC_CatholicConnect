import { Navigate, Outlet } from 'react-router-dom'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'

/**
 * Route-level read guard: shows the nested feature routes only when the role's menu lists the page at `routePath` (a role with no right to a
 * page is sent to the dashboard instead of seeing a screen whose calls the API refuses). The dashboard, the profile and the public sign-in and
 * password reset routes are never wrapped. This file exists only in this app (it is not part of the byte-identical shared set of rule F-15).
 */
export function RequireRead({ routePath }: { routePath: string }) {
  const access = useFeatureAccess(routePath)
  return access.canRead ? <Outlet /> : <Navigate to="/" replace />
}
