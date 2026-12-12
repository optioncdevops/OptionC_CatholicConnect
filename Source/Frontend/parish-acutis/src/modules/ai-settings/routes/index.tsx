import type { RouteObject } from 'react-router-dom'

/** The AI Settings screen (menu "AI Settings", feature 27 of the AI Integration group): one page, the tuning values of the AI chat kept in the database. */
export const aiSettingRoutes: RouteObject[] = [
  { path: 'ai-settings', lazy: async () => ({ Component: (await import('../pages/AISettingsPage')).default }) },
]
