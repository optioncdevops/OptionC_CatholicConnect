import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/DocumentFormPage')).default })

/**
 * The Document Library screens (menu feature 320, Administration): the documents list (`/document-library`), the document form (`/add-library-document`,
 * `/edit-library-document`, the id in `location.state`), the categories list (`/document-categories`), Document Reports (`/document-reports`), and for an Online
 * Form document its fields (`/document-form-builder`, the id in `location.state`) and its submissions (`/document-form-submissions`, the id in `location.state`
 * or chosen on the page: the bell notification of a new submission links here without one).
 */
export const documentLibraryRoutes: RouteObject[] = [
  { path: 'document-library', lazy: async () => ({ Component: (await import('../pages/DocumentLibraryListPage')).default }) },
  { path: 'add-library-document', lazy: formPage },
  { path: 'edit-library-document', lazy: formPage },
  { path: 'document-categories', lazy: async () => ({ Component: (await import('../pages/DocumentCategoryListPage')).default }) },
  { path: 'document-reports', lazy: async () => ({ Component: (await import('../reports/DocumentReportsPage')).default }) },
  { path: 'document-form-builder', lazy: async () => ({ Component: (await import('../pages/DocumentFormBuilderPage')).default }) },
  { path: 'document-form-submissions', lazy: async () => ({ Component: (await import('../pages/DocumentFormSubmissionsPage')).default }) },
]
