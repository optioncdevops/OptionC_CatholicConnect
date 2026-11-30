import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/ProgramFormPage')).default })

/** The Programs screens (feature 106): the list (`/programs`), the add (`/add-program`) and the edit (`/edit-program`, the id in `location.state`). */
export const programRoutes: RouteObject[] = [
  { path: 'programs', lazy: async () => ({ Component: (await import('../pages/ProgramListPage')).default }) },
  { path: 'add-program', lazy: formPage },
  { path: 'edit-program', lazy: formPage },
]
