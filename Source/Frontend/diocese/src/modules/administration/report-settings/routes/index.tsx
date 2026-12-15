import type { RouteObject } from 'react-router-dom'

/**
 * The Report Settings screens of the diocese (menu "Report Settings", Diocese feature 76): the page (the diocese's templates, a tab per sacrament) and the
 * certificate designer of one diocese template (`/report-settings-designer`, the template id in `location.state`).
 */
export const reportSettingRoutes: RouteObject[] = [
  { path: 'report-settings', lazy: async () => ({ Component: (await import('../pages/ReportSettingsPage')).default }) },
  { path: 'report-settings-designer', lazy: async () => ({ Component: (await import('../pages/CertificateDesignerPage')).default }) },
]
