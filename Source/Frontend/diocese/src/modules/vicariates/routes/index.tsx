import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/VicariateFormPage')).default })

/** The vicariate screens (legacy `/vicariate-details`, `/add-vicariate-profile[/:id]`; menu "Vicariate", feature 9): the list, and the add and edit form (the id in `location.state`), and the import page. */
export const vicariateRoutes: RouteObject[] = [
  { path: 'vicariates', lazy: async () => ({ Component: (await import('../pages/VicariateListPage')).default }) },
  { path: 'add-vicariate', lazy: form },
  { path: 'edit-vicariate', lazy: form },
  { path: 'import-vicariate', lazy: async () => ({ Component: (await import('../pages/VicariateImportPage')).default }) },
]
