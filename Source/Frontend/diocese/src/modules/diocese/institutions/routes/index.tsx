import type { RouteObject } from 'react-router-dom'
import { INSTITUTION_PATHS } from '../utils/institutionUtils'

const form = async () => ({ Component: (await import('../pages/InstitutionFormPage')).default })

/**
 * Institutions (menu 73, phase IN0): the list, Add Institution and Edit Institution (one form page; the id of an edit in `location.state`), Institution Details (the id and the open tab
 * in `location.state`) and Import Institutions.
 */
export const institutionRoutes: RouteObject[] = [
  { path: INSTITUTION_PATHS.list.slice(1), lazy: async () => ({ Component: (await import('../pages/InstitutionListPage')).default }) },
  { path: INSTITUTION_PATHS.add.slice(1), lazy: form },
  { path: INSTITUTION_PATHS.edit.slice(1), lazy: form },
  { path: INSTITUTION_PATHS.detail.slice(1), lazy: async () => ({ Component: (await import('../pages/InstitutionDetailPage')).default }) },
  { path: INSTITUTION_PATHS.import.slice(1), lazy: async () => ({ Component: (await import('../pages/InstitutionImportPage')).default }) },
]
