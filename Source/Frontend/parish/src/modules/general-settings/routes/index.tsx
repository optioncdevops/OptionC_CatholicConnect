import type { RouteObject } from 'react-router-dom'

/** The General Settings screen (legacy `/general-settings`; menu "General Settings", feature 65): one page with the settings form and the banner card. */
export const generalSettingRoutes: RouteObject[] = [
  { path: 'general-settings', lazy: async () => ({ Component: (await import('../pages/GeneralSettingPage')).default }) },
]
