import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/AnnouncementFormPage')).default })

/** The Announcements screens (menu feature 21): the list (`/announcements`) and the form (`/add-announcement`, `/edit-announcement`, the id in `location.state`). */
export const announcementRoutes: RouteObject[] = [
  { path: 'announcements', lazy: async () => ({ Component: (await import('../pages/AnnouncementListPage')).default }) },
  { path: 'add-announcement', lazy: formPage },
  { path: 'edit-announcement', lazy: formPage },
]