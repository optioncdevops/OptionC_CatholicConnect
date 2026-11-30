import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/NewsletterFormPage')).default })

/** The Newsletter screens (menu feature Newsletters): the list (`/newsletters`), the form (`/add-newsletter`, `/edit-newsletter`) and the view (`/view-newsletter`); the id in `location.state`. */
export const newsletterRoutes: RouteObject[] = [
  { path: 'newsletters', lazy: async () => ({ Component: (await import('../pages/NewsletterListPage')).default }) },
  { path: 'add-newsletter', lazy: formPage },
  { path: 'edit-newsletter', lazy: formPage },
  { path: 'view-newsletter', lazy: async () => ({ Component: (await import('../pages/NewsletterViewPage')).default }) },
]
