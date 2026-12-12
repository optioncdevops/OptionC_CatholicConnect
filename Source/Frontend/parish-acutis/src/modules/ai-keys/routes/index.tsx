import type { RouteObject } from 'react-router-dom'

/** The AI Keys screen (menu "AI Keys", feature 22 of the AI Integration group): the list of the platform and client keys with the activate and disable actions. */
export const aiKeyRoutes: RouteObject[] = [
  { path: 'ai-keys', lazy: async () => ({ Component: (await import('../pages/AIKeyListPage')).default }) },
]
