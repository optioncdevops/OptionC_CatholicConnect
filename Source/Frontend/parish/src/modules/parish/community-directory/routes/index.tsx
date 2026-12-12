import type { RouteObject } from 'react-router-dom'

const contactFormPage = async () => ({ Component: (await import('../pages/DirectoryContactFormPage')).default })

/**
 * The Community Directory page (`/community-directory`, feature 311, one tab per list) and its "Who to contact for..." pages (script 868, not menu entries:
 * opened from the Parish tab): the list (`/directory-contacts`), the add (`/add-directory-contact`) and the edit (`/edit-directory-contact`, the id in `location.state`).
 */
export const communityDirectoryRoutes: RouteObject[] = [
  { path: 'community-directory', lazy: async () => ({ Component: (await import('../pages/CommunityDirectoryListPage')).default }) },
  { path: 'directory-contacts', lazy: async () => ({ Component: (await import('../pages/DirectoryContactListPage')).default }) },
  { path: 'add-directory-contact', lazy: contactFormPage },
  { path: 'edit-directory-contact', lazy: contactFormPage },
]
