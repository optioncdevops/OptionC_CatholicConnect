import type { RouteObject } from 'react-router-dom'

/** The General Settings screen (legacy `/Settings`; menu "General Settings", feature 35): one page with the settings form, the time zone card, the logo card and the banner card (the digital signature card is hidden). */
export const generalSettingRoutes: RouteObject[] = [
  { path: 'settings', lazy: async () => ({ Component: (await import('../pages/GeneralSettingPage')).default }) },
]
