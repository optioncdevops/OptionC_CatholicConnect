import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/CustomReportFormPage')).default })

/**
 * The custom reports (menu feature 70, phase 13 step F): the list (`/custom-reports`, the `RoutePath` of script 054), the builder (`/add-custom-report` with the
 * type, `/edit-custom-report` with the id, both in `location.state`), the viewer (`/custom-report`) and its print page (`/custom-report-print`).
 */
export const customReportRoutes: RouteObject[] = [
  { path: 'custom-reports', lazy: async () => ({ Component: (await import('../pages/CustomReportListPage')).default }) },
  { path: 'add-custom-report', lazy: formPage },
  { path: 'edit-custom-report', lazy: formPage },
  { path: 'custom-report', lazy: async () => ({ Component: (await import('../pages/CustomReportViewPage')).default }) },
  { path: 'custom-report-print', lazy: async () => ({ Component: (await import('../pages/CustomReportPrintPage')).default }) },
]
