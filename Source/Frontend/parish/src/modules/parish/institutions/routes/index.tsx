import type { RouteObject } from 'react-router-dom'
import { INSTITUTION_PATHS } from '../utils/institutionUtils'

const form = async () => ({ Component: (await import('../pages/InstitutionFormPage')).default })

/**
 * Institutions (feature 100, phase IN1): the list (`/institutions`), Add Institution and Edit Institution (`/add-institution`, `/edit-institution`: one form page; the id of an edit in
 * `location.state`) and Institution Details (`/institution`: the id and the open tab in `location.state`). The import stays on the Diocese portal.
 */
export const institutionRoutes: RouteObject[] = [
  { path: INSTITUTION_PATHS.list.slice(1), lazy: async () => ({ Component: (await import('../pages/InstitutionListPage')).default }) },
  { path: INSTITUTION_PATHS.add.slice(1), lazy: form },
  { path: INSTITUTION_PATHS.edit.slice(1), lazy: form },
  { path: INSTITUTION_PATHS.detail.slice(1), lazy: async () => ({ Component: (await import('../pages/InstitutionDetailPage')).default }) },
]
