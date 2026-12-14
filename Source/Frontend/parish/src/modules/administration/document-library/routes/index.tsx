import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/DocumentFormPage')).default })

/**
 * The Document Library screens (menu feature 320, Administration): the documents list (`/document-library`), the document form (`/add-library-document`,
 * `/edit-library-document`, the id in `location.state`) and the categories list (`/document-categories`).
 */
export const documentLibraryRoutes: RouteObject[] = [
  { path: 'document-library', lazy: async () => ({ Component: (await import('../pages/DocumentLibraryListPage')).default }) },
  { path: 'add-library-document', lazy: formPage },
  { path: 'edit-library-document', lazy: formPage },
  { path: 'document-categories', lazy: async () => ({ Component: (await import('../pages/DocumentCategoryListPage')).default }) },
]
