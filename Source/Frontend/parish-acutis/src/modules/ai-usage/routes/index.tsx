import type { RouteObject } from 'react-router-dom'

/** The AI Usage screen (menu "AI Usage", feature 21 of the AI Integration group): the usage summary and the usage detail as tabs of one page. */
export const aiUsageRoutes: RouteObject[] = [
  { path: 'ai-usage', lazy: async () => ({ Component: (await import('../pages/AIUsagePage')).default }) },
]
