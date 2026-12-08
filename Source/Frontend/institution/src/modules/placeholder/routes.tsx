import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Institution portal whose screens are not built yet. None is pending since phase IN5 built Compliance Renewals (`Institution.ModuleFeature` 6);
 * a path added here shows "Coming Soon" with its menu title, so no menu link leads to "Not Found". Remove a path here when its module is built.
 */
export const PENDING_PATHS: readonly string[] = []

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
