import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Acutis portal whose screens are not migrated yet (.claude/phases/ParishAcutis/PHASES.md, phase 6): each shows
 * "Coming Soon" with its menu title, so no menu link leads to "Not Found". Remove a path here when its module is built.
 */
export const PENDING_PATHS = ['liturgy-calendar'] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
