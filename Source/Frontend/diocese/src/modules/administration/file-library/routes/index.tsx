import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/FileLibraryFormPage')).default })

/**
 * The File Library pages (menu feature 54), served by the legacy school system through the Diocese API's forwarder: the list, and the add
 * and edit form (the id in `location.state`).
 */
export const fileLibraryRoutes: RouteObject[] = [
  { path: 'file-library', lazy: async () => ({ Component: (await import('../pages/FileLibraryListPage')).default }) },
  { path: 'add-file', lazy: form },
  { path: 'edit-file', lazy: form },
]
