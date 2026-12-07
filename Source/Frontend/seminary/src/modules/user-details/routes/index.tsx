import { Navigate, type RouteObject } from 'react-router-dom'
import { SEMINARIANS_PATHS } from '../utils/seminariansUtils'

/** User Details (tabs Staff and Seminarians), the Add Staff and Edit Staff page (the id in location.state) and the seminarian profile (the id in `location.state`); the old `/seminarians` address opens the Seminarians tab. */
export const userDetailsRoutes: RouteObject[] = [
  { path: 'user-details', lazy: async () => ({ Component: (await import('../pages/UserDetailsPage')).default }) },
  { path: 'add-staff', lazy: async () => ({ Component: (await import('../pages/StaffFormPage')).default }) },
  { path: 'edit-staff', lazy: async () => ({ Component: (await import('../pages/StaffFormPage')).default }) },
  { path: 'seminarians', element: <Navigate to={SEMINARIANS_PATHS.list} replace /> },
  { path: 'seminarian-profile', lazy: async () => ({ Component: (await import('../pages/SeminarianProfilePage')).default }) },
]
