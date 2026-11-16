import type { RouteObject } from 'react-router-dom'

/**
 * The Badges screens (feature 30, menu path `/badges`): Print Badges (`/badges?eventId=12`, or the event picker), the Badge Templates list
 * (`/badge-templates`) and the add form (`/add-badge-template`); the event of the add form travels in the router state (rule F-22).
 */
export const badgeRoutes: RouteObject[] = [
  { path: 'badges', lazy: async () => ({ Component: (await import('../pages/BadgeListPage')).default }) },
  { path: 'badge-templates', lazy: async () => ({ Component: (await import('../pages/BadgeTemplateListPage')).default }) },
  { path: 'add-badge-template', lazy: async () => ({ Component: (await import('../pages/BadgeTemplateFormPage')).default }) },
]
