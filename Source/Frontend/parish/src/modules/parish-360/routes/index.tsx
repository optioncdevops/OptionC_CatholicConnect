import type { RouteObject } from 'react-router-dom'

/** The Parish 360 View (`/parish-360`, menu feature 111): the read-only summary of the signed-in parish. */
export const parish360Routes: RouteObject[] = [
  { path: 'parish-360', lazy: async () => ({ Component: (await import('../pages/Parish360Page')).default }) },
]
