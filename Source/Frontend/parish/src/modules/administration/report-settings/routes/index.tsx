import type { RouteObject } from 'react-router-dom'

/** The Report Settings screen (menu "Report Settings" under Administration, feature 127): one page with a card per sacrament. */
export const reportSettingRoutes: RouteObject[] = [
  { path: 'report-settings', lazy: async () => ({ Component: (await import('../pages/ReportSettingsPage')).default }) },
]
