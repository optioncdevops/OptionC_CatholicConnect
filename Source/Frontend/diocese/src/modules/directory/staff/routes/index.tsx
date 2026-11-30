import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/StaffFormPage')).default })

/** The staff screens (legacy `/staff`, `/add-staff[/:id]`; menu "Members" > "Staff Details", feature 17): the list, and the add and edit form (the id in `location.state`). */
export const staffRoutes: RouteObject[] = [
  { path: 'staff', lazy: async () => ({ Component: (await import('../pages/StaffListPage')).default }) },
  { path: 'add-staff', lazy: form },
  { path: 'edit-staff', lazy: form },
  { path: 'import-staff', lazy: async () => ({ Component: (await import('../pages/StaffImportPage')).default }) },
]
