import type { RouteObject } from 'react-router-dom'

/**
 * The Catholic Schools pages (menu "Catholic Schools": Catholic Schools 47, Catholic School Directory 48, Student Search 49), served by
 * the legacy school system through the Diocese API's forwarder: the school list, one school's details (the id in `location.state`), the
 * directory and the student search; and the U.S. Diocese Directory (menu "Diocese" > "Diocese Directory", feature 45), the other read-only
 * directory of the school system.
 */
export const catholicSchoolRoutes: RouteObject[] = [
  { path: 'catholic-schools', lazy: async () => ({ Component: (await import('../pages/CatholicSchoolListPage')).default }) },
  { path: 'catholic-school-details', lazy: async () => ({ Component: (await import('../pages/CatholicSchoolDetailsPage')).default }) },
  { path: 'catholic-school-directory', lazy: async () => ({ Component: (await import('../pages/CatholicSchoolDirectoryPage')).default }) },
  { path: 'student-search', lazy: async () => ({ Component: (await import('../pages/StudentSearchPage')).default }) },
  { path: 'diocese-directory', lazy: async () => ({ Component: (await import('../pages/DioceseDirectoryPage')).default }) },
]
