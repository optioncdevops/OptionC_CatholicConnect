import type { RouteObject } from 'react-router-dom'

/** The group screens of a donor (inside the layout): the list (menu path `/groups`) and the add and edit forms (the id in `location.state`). */
export const groupRoutes: RouteObject[] = [
  { path: 'groups', lazy: async () => ({ Component: (await import('../pages/GroupListPage')).default }) },
  { path: 'groups/add', lazy: async () => ({ Component: (await import('../pages/GroupFormPage')).default }) },
  { path: 'groups/edit', lazy: async () => ({ Component: (await import('../pages/GroupFormPage')).default }) },
]
