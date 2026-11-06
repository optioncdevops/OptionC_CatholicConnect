import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

export const placeholderRoutes: RouteObject[] = [
  { path: 'events', lazy: component },
  { path: 'donors', lazy: component },
]
