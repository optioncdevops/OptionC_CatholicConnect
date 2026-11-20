import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Diocese portal whose screens are not migrated yet (Doc/Migration/DiocesePortal/MAPPING.md and .claude/phases/Diocese/PHASES.md, phases 2 to 10):
 * each shows "Coming Soon" with its menu title, so no menu link leads to "Not Found". Remove a path here when its module is built.
 */
export const PENDING_PATHS = [
  'diocese-calendar',
  'reports/baptism', 'reports/eucharist', 'reports/confirmation', 'reports/matrimony', 'reports/anointing', 'reports/funerals',
  // Menu of 2026-11-19 (script 142, Doc/Migration/OptionCDioceseApi/03-implementation-plan.md): the all-ministries page and the school system pages (Diocese phase 11, steps D11-C to D11-G)
  'scholarships',
] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))
