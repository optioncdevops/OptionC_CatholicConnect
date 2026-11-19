import type { RouteObject } from 'react-router-dom'

/** The share link landing (outside the signed-in layout, like the sign-in page): `/share/{token}`. */
export const shareRoutes: RouteObject[] = [
  { path: '/share/:token', lazy: async () => ({ Component: (await import('../pages/ShareLandingPage')).default }) },
]
