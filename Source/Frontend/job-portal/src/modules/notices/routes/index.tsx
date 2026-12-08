import type { RouteObject } from 'react-router-dom'

/** Notices (menu Overview > Notices, every portal role): the list (`/notices`). */
export const noticeRoutes: RouteObject[] = [
  { path: 'notices', lazy: async () => ({ Component: (await import('../pages/NoticeListPage')).default }) },
]
