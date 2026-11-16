import type { RouteObject } from 'react-router-dom'

/**
 * Every path inside the signed-in layout that no module serves. The Donor menu comes from the API per role (`Donor.Menu_List`, seeded by
 * `Source/Database/Optionccom_ed/003_Donor_Menu.sql`), so the pending paths are not listed here: a path of the session's menu shows "Coming Soon"
 * with its menu title, any other path "Not Found". A module that gets built adds its own routes, which win over this catch-all.
 */
export const placeholderRoutes: RouteObject[] = [
  { path: '*', lazy: async () => ({ Component: (await import('./pages/ComingSoonPage')).default }) },
]
