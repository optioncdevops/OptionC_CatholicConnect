import type { RouteObject } from 'react-router-dom'

/** The Audit Report screen (menu feature 88): `/audit-report`. */
export const auditReportRoutes: RouteObject[] = [
  { path: 'audit-report', lazy: async () => ({ Component: (await import('../pages/AuditReportPage')).default }) },
]
