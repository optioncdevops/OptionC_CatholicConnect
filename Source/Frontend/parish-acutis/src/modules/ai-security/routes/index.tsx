import type { RouteObject } from 'react-router-dom'

/** The AI Security screen (menu "AI Security", feature 29 of the AI Integration group): one page, the blocked requests recorded from the Diocese and Parish assistants. */
export const aiSecurityRoutes: RouteObject[] = [
  { path: 'ai-security', lazy: async () => ({ Component: (await import('../pages/AISecurityListPage')).default }) },
]
