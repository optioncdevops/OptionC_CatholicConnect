import type { RouteObject } from 'react-router-dom'

/** Reports and the PDF preview of a document report (the report key and the record id in `location.state`). */
export const reportsRoutes: RouteObject[] = [
  { path: 'reports', lazy: async () => ({ Component: (await import('../pages/ReportsPage')).default }) },
  { path: 'report-preview', lazy: async () => ({ Component: (await import('../pages/ReportPreviewPage')).default }) },
]
