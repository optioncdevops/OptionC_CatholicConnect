import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/OrganizationFormPage')).default })

/** The organisation screens (menu "Organizations", feature 14): the list and the add and edit form (the id in `location.state`). */
export const organizationRoutes: RouteObject[] = [
  { path: 'organizations', lazy: async () => ({ Component: (await import('../pages/OrganizationListPage')).default }) },
  { path: 'add-organization', lazy: form },
  { path: 'edit-organization', lazy: form },
]

/** The access-rights screen (menu "Organization Rights", feature 15): its own routes, so the router guards it with its own menu right. */
export const organizationAccessRightRoutes: RouteObject[] = [
  { path: 'organization-access-rights', lazy: async () => ({ Component: (await import('../pages/OrganizationAccessRightsPage')).default }) },
]
