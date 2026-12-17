import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Diocese portal that have no screen (yet): each shows a placeholder with its title, so no menu link leads to "Not Found". Remove a path
 * here when its module is built.
 */
export const PENDING_PATHS = [
  // The sacrament reports, not migrated yet (Doc/Migration/DiocesePortal/MAPPING.md, .claude/phases/Diocese/PHASES.md): "Coming Soon".
  'reports/baptism', 'reports/eucharist', 'reports/confirmation', 'reports/matrimony', 'reports/anointing', 'reports/funerals',
  // Scholarships (menu of 2026-11-19, script 144): deferred by the owner (decision O11, Diocese phase 11 step D11-F), not being migrated; the page says so.
  'scholarships',
] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
