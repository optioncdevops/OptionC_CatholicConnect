import type { RouteObject } from 'react-router-dom'

/** Administration > Audit Log (read only). */
export const auditLogRoutes: RouteObject[] = [
  { path: 'audit-log', lazy: async () => ({ Component: (await import('../pages/AuditLogPage')).default }) },
]
