import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/FormTemplateFormPage')).default })

/**
 * The form-template screens (menu Hiring > Form Templates, posters only: the router puts them inside its poster guard): the list (`/form-templates`) and the
 * form (`/add-form-template`, `/edit-form-template`, the id in `location.state`).
 */
export const formTemplateRoutes: RouteObject[] = [
  { path: 'form-templates', lazy: async () => ({ Component: (await import('../pages/FormTemplateListPage')).default }) },
  { path: 'add-form-template', lazy: formPage },
  { path: 'edit-form-template', lazy: formPage },
]
