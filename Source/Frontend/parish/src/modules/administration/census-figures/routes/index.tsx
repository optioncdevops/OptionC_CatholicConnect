import type { RouteObject } from 'react-router-dom'

/** Parish Census Figures (menu "Census Figures", Administration): one report page, no add or edit form. */
export const censusFigureRoutes: RouteObject[] = [
  { path: 'census-figures', lazy: async () => ({ Component: (await import('../pages/CensusFigurePage')).default }) },
]
