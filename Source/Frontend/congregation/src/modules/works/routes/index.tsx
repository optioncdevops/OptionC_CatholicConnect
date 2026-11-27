import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/WorkFormPage')).default })

/** Works: the schools, hospitals, retreat houses and other works of the congregation (Provincial only), Add Work and Edit Work (the work id in `location.state`). */
export const workRoutes: RouteObject[] = [
  { path: 'works', lazy: async () => ({ Component: (await import('../pages/WorkListPage')).default }) },
  { path: 'add-work', lazy: form },
  { path: 'edit-work', lazy: form },
]
