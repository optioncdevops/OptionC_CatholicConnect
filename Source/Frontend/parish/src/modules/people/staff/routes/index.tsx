import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/StaffFormPage')).default })

/** The Staff screens (feature 7): the list (`/staff`), the add (`/add-staff`) and the edit (`/edit-staff`, the id in `location.state`). */
export const staffRoutes: RouteObject[] = [
  { path: 'staff', lazy: async () => ({ Component: (await import('../pages/StaffListPage')).default }) },
  { path: 'add-staff', lazy: formPage },
  { path: 'edit-staff', lazy: formPage },
]
