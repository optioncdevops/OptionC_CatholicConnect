import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/MemberFormPage')).default })

/** The Members screens (feature 6): the list (`/members`), the add (`/add-member`) and the edit (`/edit-member`, the id in `location.state`). */
export const memberRoutes: RouteObject[] = [
  { path: 'members', lazy: async () => ({ Component: (await import('../pages/MemberListPage')).default }) },
  { path: 'add-member', lazy: formPage },
  { path: 'edit-member', lazy: formPage },
]
