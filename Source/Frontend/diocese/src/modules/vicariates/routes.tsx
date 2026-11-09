import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('./pages/VicariateFormPage')).default })

/** The vicariate screens (legacy `/vicariate-details`, `/add-vicariate-profile[/:id]`; menu "Vicariate", feature 9). */
export const vicariateRoutes: RouteObject[] = [
  { path: 'vicariates', lazy: async () => ({ Component: (await import('./pages/VicariateListPage')).default }) },
  { path: 'vicariates/new', lazy: form },
  { path: 'vicariates/:id/edit', lazy: form },
]
