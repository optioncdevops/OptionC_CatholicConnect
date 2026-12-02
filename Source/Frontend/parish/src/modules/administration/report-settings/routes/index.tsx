import type { RouteObject } from 'react-router-dom'

/**
 * The Report Settings screens (menu "Report Settings" under Administration, feature 127): the page with a tab per sacrament (`/report-settings`) and the
 * Add Template form of a custom template (`/add-certificate-template`, the sacrament in `location.state`).
 */
export const reportSettingRoutes: RouteObject[] = [
  { path: 'report-settings', lazy: async () => ({ Component: (await import('../pages/ReportSettingsPage')).default }) },
  { path: 'add-certificate-template', lazy: async () => ({ Component: (await import('../pages/CertificateTemplateFormPage')).default }) },
]
