import type { RouteObject } from 'react-router-dom'

/** The AI Providers & Models screen (menu "AI Providers & Models", feature 23 of the AI Integration group): providers, models and token weights as tabs of one page. */
export const aiProviderRoutes: RouteObject[] = [
  { path: 'ai-providers', lazy: async () => ({ Component: (await import('../pages/AIProviderPage')).default }) },
]
