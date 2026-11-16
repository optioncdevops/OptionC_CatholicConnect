import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/ContactFormPage')).default })

/**
 * The Contact Directory screens (feature 15, menu path `/contact-directory`): the Contacts and Parish Users tabs, the add (`/add-contact`) and the edit
 * or view (`/edit-contact`); the contact id travels in the router state (rule F-22).
 */
export const contactRoutes: RouteObject[] = [
  { path: 'contact-directory', lazy: async () => ({ Component: (await import('../pages/ContactListPage')).default }) },
  { path: 'add-contact', lazy: formPage },
  { path: 'edit-contact', lazy: formPage },
]
