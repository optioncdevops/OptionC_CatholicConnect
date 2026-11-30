import type { RouteObject } from 'react-router-dom'

/**
 * The Badges screens (feature 30, menu path `/badges`): the Badge Templates list (`/badge-templates`) and the add form (`/add-badge-template`); the event of the add form travels in
 * the router state (rule F-22). Print Badges is the Badges section of the Registrations page (`/badges` is a route of the Orders module, `BadgesPanel`).
 */
export const badgeRoutes: RouteObject[] = [
  { path: 'badge-templates', lazy: async () => ({ Component: (await import('../pages/BadgeTemplateListPage')).default }) },
  { path: 'add-badge-template', lazy: async () => ({ Component: (await import('../pages/BadgeTemplateFormPage')).default }) },
]
