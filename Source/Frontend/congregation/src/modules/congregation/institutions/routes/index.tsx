import type { RouteObject } from 'react-router-dom'
import { INSTITUTION_COMPLIANCE_PATH } from '../utils/institutionComplianceUtils'
import { INSTITUTION_REPORT_PATH } from '../utils/institutionReportUtils'
import { INSTITUTION_PATHS } from '../utils/institutionUtils'

const form = async () => ({ Component: (await import('../pages/InstitutionFormPage')).default })

/**
 * Institutions (menu 8, formerly Works; Institutions phase IN1, Provincial only): the list, Add Institution and Edit Institution (one form page; the id of an edit in
 * `location.state`), Institution Details (the id and the open tab in `location.state`) and the Institution Report of phase IN4 (`reports/`, the right of menu 8). No import in this phase.
 */
export const institutionRoutes: RouteObject[] = [
  { path: INSTITUTION_PATHS.list.slice(1), lazy: async () => ({ Component: (await import('../pages/InstitutionListPage')).default }) },
  { path: INSTITUTION_PATHS.add.slice(1), lazy: form },
  { path: INSTITUTION_PATHS.edit.slice(1), lazy: form },
  { path: INSTITUTION_PATHS.detail.slice(1), lazy: async () => ({ Component: (await import('../pages/InstitutionDetailPage')).default }) },
  { path: INSTITUTION_REPORT_PATH.slice(1), lazy: async () => ({ Component: (await import('../reports/InstitutionReportPage')).default }) },
  { path: INSTITUTION_COMPLIANCE_PATH.slice(1), lazy: async () => ({ Component: (await import('../reports/InstitutionComplianceReportPage')).default }) },
]
