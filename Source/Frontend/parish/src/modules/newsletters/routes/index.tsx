import type { RouteObject } from 'react-router-dom'

/** The Newsletters screen (menu feature 20); a newsletter is added and edited in a dialog. */
export const newsletterRoutes: RouteObject[] = [
  { path: 'newsletters', lazy: async () => ({ Component: (await import('../pages/NewsletterListPage')).default }) },
]