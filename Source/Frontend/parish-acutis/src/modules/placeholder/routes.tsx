import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/** The one module of this app, standing in until the backend service has endpoints. Replace it with the real module and its routes. */
export const placeholderRoutes: RouteObject[] = [{ path: 'parish-acutis', lazy: component }]
