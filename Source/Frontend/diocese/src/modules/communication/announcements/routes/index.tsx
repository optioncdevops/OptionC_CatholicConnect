import type { RouteObject } from 'react-router-dom'
import { ANNOUNCEMENT_PATHS } from '../utils/announcementUtils'

const list = async () => ({ Component: (await import('../pages/AnnouncementListPage')).default })
const form = async () => ({ Component: (await import('../pages/AnnouncementFormPage')).default })
const view = async () => ({ Component: (await import('../pages/AnnouncementViewPage')).default })

/** The Announcements screens (menu "Announcements" 5): the list, the add and edit form and the view (the id in `location.state`). The paths come from `ANNOUNCEMENT_PATHS`, so the menu route, the screens and the feature right use the same text. */
export const announcementRoutes: RouteObject[] = [
  { path: ANNOUNCEMENT_PATHS.list.slice(1), lazy: list },
  { path: ANNOUNCEMENT_PATHS.add.slice(1), lazy: form },
  { path: ANNOUNCEMENT_PATHS.edit.slice(1), lazy: form },
  { path: ANNOUNCEMENT_PATHS.view.slice(1), lazy: view },
]
