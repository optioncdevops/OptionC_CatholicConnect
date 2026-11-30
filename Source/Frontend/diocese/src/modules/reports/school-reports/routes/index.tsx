import type { RouteObject } from 'react-router-dom'

const adHocForm = async () => ({ Component: (await import('../pages/AdHocReportFormPage')).default })

/**
 * The School Reports pages (menu "School Reports", feature 58), served by the legacy school system through the Diocese API's forwarder:
 * the report catalogue, one report screen (the report key in `location.state`), the School Days approval, and the ad hoc reports (the
 * list, and the builder: add with the type in `location.state`, edit with the type and the id).
 */
export const schoolReportRoutes: RouteObject[] = [
  { path: 'school-reports', lazy: async () => ({ Component: (await import('../pages/SchoolReportListPage')).default }) },
  { path: 'school-report', lazy: async () => ({ Component: (await import('../pages/SchoolReportPage')).default }) },
  { path: 'school-days', lazy: async () => ({ Component: (await import('../pages/SchoolDaysPage')).default }) },
  { path: 'ad-hoc-reports', lazy: async () => ({ Component: (await import('../pages/AdHocReportListPage')).default }) },
  { path: 'add-ad-hoc-report', lazy: adHocForm },
  { path: 'edit-ad-hoc-report', lazy: adHocForm },
]
