import type { RouteObject } from 'react-router-dom'

/** The organisation screens of the SuperAdmin (inside the layout): the list, the add and edit forms (the id in `location.state`) and the access rights. */
export const organizationRoutes: RouteObject[] = [
  { path: 'organizations', lazy: async () => ({ Component: (await import('../pages/OrganizationListPage')).default }) },
  { path: 'add-organization', lazy: async () => ({ Component: (await import('../pages/OrganizationFormPage')).default }) },
  { path: 'edit-organization', lazy: async () => ({ Component: (await import('../pages/OrganizationFormPage')).default }) },
  { path: 'organization-access-rights', lazy: async () => ({ Component: (await import('../pages/OrganizationAccessRightsPage')).default }) },
]
