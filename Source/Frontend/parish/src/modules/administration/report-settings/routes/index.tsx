import type { RouteObject } from 'react-router-dom'

/**
 * The Report Settings screens (menu "Report Settings" under Administration, feature 127): the page (the parish's templates and a card per sacrament) and the certificate
 * designer of one parish template (`/report-settings-designer`, the template id in `location.state`).
 */
export const reportSettingRoutes: RouteObject[] = [
  { path: 'report-settings', lazy: async () => ({ Component: (await import('../pages/ReportSettingsPage')).default }) },
  { path: 'report-settings-designer', lazy: async () => ({ Component: (await import('../pages/CertificateDesignerPage')).default }) },
]
