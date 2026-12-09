import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/DocumentFormPage')).default })

/** Documents (menu group Institution, feature 4): the list, Upload Document and Edit Document (the id in `location.state`, F-22). */
export const documentRoutes: RouteObject[] = [
  { path: 'documents', lazy: async () => ({ Component: (await import('../pages/DocumentListPage')).default }) },
  { path: 'add-document', lazy: formPage },
  { path: 'edit-document', lazy: formPage },
]
