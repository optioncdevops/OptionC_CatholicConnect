import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/StaffFormPage')).default })

/** Staff (menu group Institution, feature 3): the list, Add Staff and Edit Staff (the id in `location.state`, F-22), Staff Details and Import Staff (a button on the list, no menu). */
export const staffRoutes: RouteObject[] = [
  { path: 'staff', lazy: async () => ({ Component: (await import('../pages/StaffListPage')).default }) },
  { path: 'add-staff', lazy: formPage },
  { path: 'edit-staff', lazy: formPage },
  { path: 'staff-details', lazy: async () => ({ Component: (await import('../pages/StaffDetailPage')).default }) },
  { path: 'import-staff', lazy: async () => ({ Component: (await import('../pages/StaffImportPage')).default }) },
]
