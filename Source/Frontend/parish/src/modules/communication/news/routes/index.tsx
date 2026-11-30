import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/NewsFormPage')).default })

/** The News screens (menu feature News under Communication 17): the list (`/news`), the form (`/add-news`, `/edit-news`) and the view (`/view-news`); the id in `location.state`. */
export const newsRoutes: RouteObject[] = [
  { path: 'news', lazy: async () => ({ Component: (await import('../pages/NewsListPage')).default }) },
  { path: 'add-news', lazy: formPage },
  { path: 'edit-news', lazy: formPage },
  { path: 'view-news', lazy: async () => ({ Component: (await import('../pages/NewsViewPage')).default }) },
]
